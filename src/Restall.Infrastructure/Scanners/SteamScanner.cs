// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Interfaces;
using Restall.Infrastructure.Scanners.Common;
using Restall.Infrastructure.Scanners.Common.Enums;
using Restall.Infrastructure.Scanners.Parsers;
using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Restall.Infrastructure.Scanners;

internal sealed partial class SteamScanner : IGameScanner
{
    private const string SteamAppsFolderName = "steamapps";
    private const string LibraryFoldersFileName = "libraryfolders.vdf";
    private const string CommonFolderName = "common";
    private const string AppManifestPrefix = "appmanifest_";
    private const string AppManifestSearchPattern = "appmanifest_*.acf";
    private const string AppCacheFolderName = "appcache";
    private const string AppInfoFolderName = "appinfo";



    private readonly ILogger<SteamScanner> _logger;
    private readonly HostFolders _hostFolders;
    private readonly IRegistryReader _registryReader;

    public SteamScanner(
        ILogger<SteamScanner> logger,
        HostFolders hostFolders,
        IRegistryReader registryReader
    )
    {
        _logger = logger;
        _hostFolders = hostFolders;
        _registryReader = registryReader;
    }

    public GameSource Source => GameSource.Steam;

    private const Game.Platform Platform = Game.Platform.Steam;
    public SourceAvailability CheckAvailability() => GameScanHelper.GetPathAvailability(FindSteamRoot());

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => ScanSteamRoot(FindSteamRoot()), cancellationToken);

    private string FindSteamRoot() => SteamLayout.FindRoot(_hostFolders, _registryReader);

    private Result<ImmutableArray<ScannedGame>> ScanSteamRoot(string steamRoot)
    {
        List<ScannedGame> games = [];
        var entriesSkipped = false;
        var librariesResult = GetSteamLibraries(steamRoot);

        if (!librariesResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(librariesResult.Message,
                librariesResult.ErrorType,
                librariesResult.Exception);


        foreach (var library in librariesResult.Value!)
        {
            var libraryResult = ScanSteamLibrary(steamRoot, library);
            if (!libraryResult.IsSuccess)
            {
                LogSteamLibraryScanFailure(library, libraryResult.Exception!);
                entriesSkipped = true;
                continue;
            }

            games.AddRange(libraryResult.Value);

            if (libraryResult.IsPartial)
                entriesSkipped = true;
        }

        if (entriesSkipped)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private Result<ImmutableArray<ScannedGame>> ScanSteamLibrary(string steamRoot, string library)
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        var steamapps = Path.Combine(library, SteamAppsFolderName);
        var steamappsPresence = GameScanHelper.GetPathAvailability(steamapps).Presence;

        if (steamappsPresence is SourcePresence.NotFound)
        {
            LogSteamAppsFolderNotFound(steamapps);
            return Result<ImmutableArray<ScannedGame>>.Success([]);
        }

        if (steamappsPresence is SourcePresence.AccessDenied)
            return Result<ImmutableArray<ScannedGame>>.Partial([],
                warningType: WarningType.GameScanEntriesSkipped);

        var acfFilesResult = FileSystemHelper.GetFiles(steamapps, AppManifestSearchPattern);

        if (!acfFilesResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(acfFilesResult.Message, acfFilesResult.ErrorType,
                acfFilesResult.Exception);
        var appInfos = GetAppInfos(steamRoot, acfFilesResult.Value!);
        foreach (var acf in acfFilesResult.Value!)
        {
            var appId = GetAppId(acf);
            var contentResult = FileSystemHelper.ReadAllText(acf);
            if (!contentResult.IsSuccess)
            {
                LogSteamAcfFileReadFailure(acf, contentResult.Exception!);
                skippedCount++;
                continue;
            }

            var content = contentResult.Value!;

            var name = GameScanHelper.ExtractVdfValue(content, "name");
            var installDir = GameScanHelper.ExtractVdfValue(content, "installdir");

            if (name is null)
            {
                LogSteamGameNameNotFound(appId, acf);
                skippedCount++;
                continue;
            }

            if (installDir is null)
            {
                LogSteamInstallDirectoryNotFound(name, appId);
                skippedCount++;
                continue;
            }


            if (appInfos.TryGetValue(ParseAppId(appId), out var appInfo))
            {
                if (!appInfo.IsGame)
                {
                    LogSteamAppNotAGame(name, appId, appInfo.Type);
                    continue;
                }
            }
            else if (NonGameFilter.NonGame(name) || NonGameFilter.NonGame(installDir))
            {
                continue;
            }


            var rootPath = Path.Combine(steamapps, CommonFolderName, installDir);
            var rootPresence = GameScanHelper.GetPathAvailability(rootPath).Presence;

            if (rootPresence is SourcePresence.NotFound)
            {
                LogSteamRootPathNotFound(rootPath, name, appId);
                continue;
            }

            if (rootPresence is SourcePresence.AccessDenied)
            {
                skippedCount++;
                continue;
            }

            if (appInfo is not null && IsNativeBuild(rootPath, appInfo.UsableLaunchOptions))
                continue;

            games.AddRange(GameExpander.ExpandCollection(
                new ScannedGame(name, rootPath, Platform, appId)));
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private Result<List<string>> GetSteamLibraries(string path)
    {
        List<string> libraries = [];
        var vdfPath = Path.Combine(path, SteamAppsFolderName, LibraryFoldersFileName);
        var contentResult = FileSystemHelper.ReadAllText(vdfPath);
        if (contentResult.ErrorType is ErrorType.FileNotFound)
            return Result<List<string>>.Success([path]);
        if (!contentResult.IsSuccess)
            return Result<List<string>>.Error(contentResult.Message, contentResult.ErrorType, contentResult.Exception);
        var content = contentResult.Value!;

        foreach (Match match in RegexHelper.SteamLibraryRegex.Matches(content))
        {
            var libraryPath = GameScanHelper.NormalizePath(match.Groups[1].Value.Replace(@"\\", @"\"));

            if (libraryPath is not null && !libraries.Contains(libraryPath))
                libraries.Add(libraryPath);
        }

        return Result<List<string>>.Success(libraries);
    }

    private Dictionary<uint, SteamAppInfo> GetAppInfos(string steamRoot, string[] acfFiles)
    {
        var appInfos = new Dictionary<uint, SteamAppInfo>();
        var appIds = acfFiles.Select(acf => ParseAppId(GetAppId(acf))).ToHashSet();
        foreach (var shard in appIds.Select(SteamAppInfoParser.GetShardIndex).Distinct())
        {
            var path = Path.Combine(steamRoot, AppCacheFolderName, AppInfoFolderName, $"appinfo_{shard:x2}.vdf");
            var streamResult = FileSystemHelper.OpenRead(path);
            if (!streamResult.IsSuccess) continue;
            using var stream = streamResult.Value!;
            var appInfosResult = SteamAppInfoParser.AppInfoParser(stream, appIds);
            if (!appInfosResult.IsSuccess) continue;
            foreach (var (appId, appInfo) in appInfosResult.Value!)
                appInfos[appId] = appInfo;
        }
        return appInfos;
    }

    private static string GetAppId(string acf) =>
        Path.GetFileNameWithoutExtension(acf).Replace(AppManifestPrefix, "");

    private static uint ParseAppId(string appId) => uint.TryParse(appId, out var id) ? id : 0;

    private static bool IsNativeBuild(string rootPath, ImmutableArray<SteamLaunchOption> launchOptions)
    {
        var foundLinuxBuild = false;
        foreach (var option in launchOptions)
        {
            if (option.OwnsDlc) continue;
            var path = Path.Combine(rootPath, option.Executable.Replace('\\', '/'));

            var format = ExecutableFormatReader.Read(path);

            if (format is ExecutableFormat.Windows)
                return false;
            if (format is ExecutableFormat.Linux)
                foundLinuxBuild = true;
        }

        return foundLinuxBuild;
    }
}
