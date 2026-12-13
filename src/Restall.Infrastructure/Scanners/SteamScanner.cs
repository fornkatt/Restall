// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Common;
using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
internal sealed partial class SteamScanner : IGameScanner
{
    private readonly ILogger<SteamScanner> _logger;
    private readonly IPathService _pathService;

    public SteamScanner(
        ILogger<SteamScanner> logger,
        IPathService pathService
    )
    {
        _logger = logger;
        _pathService = pathService;
    }

    public GameSource Source => GameSource.Steam;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanSteam, cancellationToken);

    private Result<ImmutableArray<ScannedGame>> ScanSteam()
    {
        List<ScannedGame> games = [];
        var steamPath = GameScanHelper.NormalizePath(GetInstallPath());

        if (string.IsNullOrWhiteSpace(steamPath))
            return Result<ImmutableArray<ScannedGame>>.Success([]);
        // not installed → silent
        var librariesResult = GetSteamLibraries(steamPath);
        if (!librariesResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(librariesResult.Message,
                librariesResult.ErrorType, librariesResult.Exception);

        foreach (var library in librariesResult.Value!)
            games.AddRange(ScanSteamLibrary(library));
        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private string? GetInstallPath() =>
        OperatingSystem.IsWindows()
            ? GameScanHelper.ReadRegistry(@"Valve\Steam", "SteamPath")
            : _pathService.GetSteamLinuxPaths().FirstOrDefault(Directory.Exists);


    private List<ScannedGame> ScanSteamLibrary(string library)
    {
        List<ScannedGame> games = [];
        var steamapps = Path.Combine(library, "steamapps");

        if (!Directory.Exists(steamapps))
        {
            LogSteamAppsFolderNotFound(steamapps);
            return [];
        }


        foreach (var acf in Directory.GetFiles(steamapps, "appmanifest_*.acf"))
        {
            var appId = Path.GetFileNameWithoutExtension(acf).Replace("appmanifest_", "");

            try
            {
                var content = File.ReadAllText(acf);
                var name = GameScanHelper.ExtractVdfValue(content, "name");
                var installDir = GameScanHelper.ExtractVdfValue(content, "installdir");

                if (name is null)
                {
                    LogSteamGameNameNotFound(appId, acf);
                    continue;
                }

                if (installDir is null)
                {
                    LogSteamInstallDirectoryNotFound(name, appId);
                    continue;
                }

                if (GameScanHelper.NonGame(name)) continue;
                if (GameScanHelper.NonGame(installDir)) continue;

                var rootPath = Path.Combine(steamapps, "common", installDir);

                if (!Directory.Exists(rootPath))
                {
                    LogSteamRootPathNotFound(rootPath, name, appId);
                    continue;
                }

                games.AddRange(GameExpander.ExpandCollection(
                    new ScannedGame(name, rootPath, Game.Platform.Steam, appId)));
            }
            catch (Exception ex)
            {
                LogSteamAcfFilesParseFailure(acf, ex);
            }
        }

        return games;
    }

    private Result<List<string>> GetSteamLibraries(string path)
    {
        var libraries = new List<string>();
        var vdfPath = Path.Combine(path, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdfPath)) return Result<List<string>>.Success([]);


        string content;

        try
        {
            content = File.ReadAllText(vdfPath);
        }
        catch (Exception ex)
        {
            //Unsure about this
            LogSteamLibraryFolderVdfReadFailure(vdfPath, ex);
            return Result<List<string>>.Error("Failed to read Steam's libraryfolders.vdf",
                ErrorType.FileSystemError, ex);
        }

        foreach (Match match in RegexHelper.SteamLibraryRegex.Matches(content))
        {
            var libraryPath = GameScanHelper.NormalizePath(match.Groups[1].Value.Replace(@"\\", @"\"));

            if (Directory.Exists(libraryPath) && !libraries.Contains(libraryPath))
                libraries.Add(libraryPath);
        }

        return Result<List<string>>.Success(libraries);
    }
}
