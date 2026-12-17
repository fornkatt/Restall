// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Parsers;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Scanners;

internal sealed partial class HeroicScanner : IGameScanner
{
    private const string LegendaryConfigFolderName = "legendaryConfig";
    private const string LegendaryFolderName = "legendary";
    private const string GOGStoreFolderName = "gog_store";
    private const string InstalledFileName = "installed.json";

    private readonly ILogger<HeroicScanner> _logger;
    private readonly HostFolders _hostFolders;

    public HeroicScanner(
        ILogger<HeroicScanner> logger,
        HostFolders hostFolders)
    {
        _logger = logger;
        _hostFolders = hostFolders;
    }

    public GameSource Source => GameSource.Heroic;

    private static readonly Game.Platform[] s_stores = [Game.Platform.Epic, Game.Platform.GOG];

    public SourceAvailability CheckAvailability() => GameScanHelper.GetPathAvailability(FindHeroicRoot());

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default)
        => Task.Run(() => ScanHeroicRoot(FindHeroicRoot()), cancellationToken);

    private string FindHeroicRoot() => HeroicLayout.FindRoot(_hostFolders);

    private Result<ImmutableArray<ScannedGame>> ScanHeroicRoot(string heroicRoot)
    {
        List<ScannedGame> games = [];
        var entriesSkipped = false;

        foreach (var platform in s_stores)
        {
            var libraryResult = ScanHeroicLibrary(heroicRoot, platform);
            if (!libraryResult.IsSuccess)
            {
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

    private Result<ImmutableArray<ScannedGame>> ScanHeroicLibrary(string root, Game.Platform platform)
    {
        List<ScannedGame> games = [];
        var installedPath = GetInstalledPath(root, platform);
        var skippedCount = 0;
        var installedJsonResult = GameScanHelper.ReadAllText(installedPath);
        var libraryPath = HeroicLayout.GetLibraryPath(root, platform);

        if (installedJsonResult.ErrorType is ErrorType.FileNotFound)
        {
            InstalledEmpty(platform, installedPath);
            return Result<ImmutableArray<ScannedGame>>.Success([]);
        }

        if (!installedJsonResult.IsSuccess)
        {
            InstalledJsonReadFailure(platform, installedPath, installedJsonResult.Exception!);
            return Result<ImmutableArray<ScannedGame>>.Error(installedJsonResult.Message,
                installedJsonResult.ErrorType, installedJsonResult.Exception);
        }


        var installedResult = HeroicInstalledParser.InstalledParser(installedJsonResult.Value!, platform);
        if (!installedResult.IsSuccess)
        {
            InstalledJsonReadFailure(platform, installedPath, installedResult.Exception!);
            return Result<ImmutableArray<ScannedGame>>.Error(installedResult.Message,
                installedResult.ErrorType, installedResult.Exception);
        }

        var titlesResult = GetLibraryTitles(libraryPath, platform);
        if (!titlesResult.IsSuccess)
        {
            return Result<ImmutableArray<ScannedGame>>.Error(titlesResult.Message, titlesResult.ErrorType,
                titlesResult.Exception);
        }

        var titles = titlesResult.Value!;

        foreach (var entry in installedResult.Value!)
        {
            if (entry.IsDlc) continue;
            if (string.IsNullOrEmpty(entry.AppName))
            {
                skippedCount++;
                AppNameNotFound(platform, entry.InstallPath);
                continue;
            }

            var installPath = GameScanHelper.NormalizePath(entry.InstallPath);
            if (installPath is null)
            {
                skippedCount++;
                InstallPathNotFound(platform, entry.AppName);
                continue;
            }

            if (!titles.TryGetValue(entry.AppName, out var title))
            {
                skippedCount++;
                LibraryEntryNotFound(platform, entry.AppName, libraryPath);
                continue;
            }

            if (string.IsNullOrEmpty(title))
            {
                skippedCount++;
                GameNameNotFound(platform, entry.AppName, entry.InstallPath);
                continue;
            }

            var installPresence = GameScanHelper.GetPathAvailability(installPath).Presence;

            if (installPresence is SourcePresence.NotFound) continue;

            if (installPresence is SourcePresence.AccessDenied)
            {
                skippedCount++;
                continue;
            }

            games.Add(new ScannedGame(
                title,
                installPath,
                platform,
                entry.AppName));
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);
        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private static string GetInstalledPath(string heroicRoot, Game.Platform platform) => platform switch
    {
        Game.Platform.Epic => Path.Combine(heroicRoot, LegendaryConfigFolderName, LegendaryFolderName,
            InstalledFileName),
        Game.Platform.GOG => Path.Combine(heroicRoot, GOGStoreFolderName, InstalledFileName),
        _ => throw new ArgumentOutOfRangeException(nameof(platform), "Unsupported Platform")
    };

    private Result<Dictionary<string, string>> GetLibraryTitles(string libraryPath, Game.Platform platform)
    {
        var titles = new Dictionary<string, string>();

        var libraryJsonResult = GameScanHelper.ReadAllText(libraryPath);

        if (libraryJsonResult.ErrorType is ErrorType.FileNotFound)
        {
            LibraryEmpty(platform, libraryPath);
            return Result<Dictionary<string, string>>.Success(titles);
        }

        if (!libraryJsonResult.IsSuccess)
        {
            HeroicLibraryReadFailure(platform, libraryPath, libraryJsonResult.Exception!);
            return Result<Dictionary<string, string>>.Error(libraryJsonResult.Message, libraryJsonResult.ErrorType,
                libraryJsonResult.Exception);
        }

        var libraryResult = HeroicLibraryParser.LibraryParser(libraryJsonResult.Value!, platform);
        if (!libraryResult.IsSuccess)
        {
            HeroicLibraryReadFailure(platform, libraryPath, libraryResult.Exception!);
            return Result<Dictionary<string, string>>.Error(libraryResult.Message,
                libraryResult.ErrorType, libraryResult.Exception);
        }

        foreach (var entry in libraryResult.Value!)
            titles.TryAdd(entry.AppName, entry.Title);

        return Result<Dictionary<string, string>>.Success(titles);
    }
}
