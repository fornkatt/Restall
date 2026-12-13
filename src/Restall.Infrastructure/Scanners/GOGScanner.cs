// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Logging;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs.Heroic;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Heroic;
using System.Collections.Immutable;
using System.Runtime.Versioning;


namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
internal sealed partial class GOGScanner : IGameScanner
{
    private readonly ILogger<GOGScanner> _logger;
    private readonly IPathService _pathService;

    public GOGScanner(
        ILogger<GOGScanner> logger,
        IPathService pathService)
    {
        _logger = logger;
        _pathService = pathService;
    }

    public GameSource Source => GameSource.GOGGalaxy;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanGOG, cancellationToken);


    private const Game.Platform Platform = Game.Platform.GOG;

    private Result<ImmutableArray<ScannedGame>> ScanGOG()
    {
        List<ScannedGame> games = [];

        if (OperatingSystem.IsWindows())
            games.AddRange(ScanGOGLibrary());

        if (!Directory.Exists(_pathService.GetHeroicPath()))
            return Result<ImmutableArray<ScannedGame>>.Success([.. games]);

        var heroic = ScanHeroicLibrary();
        if (heroic.IsSuccess)
        {
            games.AddRange(heroic.Value!);
            return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
        }

        return games.Count > 0
            ? Result<ImmutableArray<ScannedGame>>.Partial([.. games], heroic.Message,
                WarningType.GameScanEntriesSkipped)
            : Result<ImmutableArray<ScannedGame>>.Error(heroic.Message, heroic.ErrorType, heroic.Exception);
    }

    [SupportedOSPlatform("windows")]
    private List<ScannedGame> ScanGOGLibrary()
    {
        List<ScannedGame> games = [];

        using var key = GameScanHelper.GetOpenRegistryKey(@"GOG.com\Games");
        if (key is null) return [];

        foreach (var subName in key.GetSubKeyNames())
        {
            try
            {
                using var gameKey = key.OpenSubKey(subName);
                if (gameKey is null) continue;

                var name = GameScanHelper.GetRegistryValue(gameKey, "GAMENAME", "GameName", "gameName");
                var path = GameScanHelper.GetRegistryValue(gameKey, "PATH", "path");

                if (string.IsNullOrEmpty(name))
                {
                    LogGOGGameDisplayNameEmpty(subName);
                    continue;
                }

                if (!Directory.Exists(path))
                {
                    LogGOGInstallPathNotFound(name, subName);
                    continue;
                }

                games.Add(new ScannedGame(
                    name,
                    path,
                    Platform,
                    subName));
            }

            catch (Exception ex)
            {
                LogGOGLibraryScanFailure(subName, ex);
            }
        }

        return games;
    }

    private Result<List<ScannedGame>> ScanHeroicLibrary()
    {
        List<ScannedGame> games = [];

        var installedJsonPath = _pathService.GetHeroicInstalledPath(Platform);
        var gogLibraryJsonPath = _pathService.GetHeroicStoreCache(Platform, "gog_library.json");

        if (!File.Exists(installedJsonPath) || !File.Exists(gogLibraryJsonPath))
            return Result<List<ScannedGame>>.Success([]);


        List<HeroicInstalledGame> installedGames;
        try
        {
            var installedJson = File.ReadAllText(installedJsonPath);
            installedGames = HeroicInstalledParser.InstalledParser(installedJson, Platform);
        }
        catch (Exception ex)
        {
            _logger.HeroicInstalledJsonReadFailure(Platform, installedJsonPath, ex);
            return Result<List<ScannedGame>>.Error("Couldn't read Heroic's installed.json",
                ErrorType.JsonParseFailure, ex);
        }

        if (installedGames.Count == 0)
        {
            _logger.HeroicInstalledEmpty(Platform, installedJsonPath);
            return Result<List<ScannedGame>>.Success([]);
        }

        var libraryTitles = new Dictionary<string, string>();

        try
        {
            var libraryJson = File.ReadAllText(gogLibraryJsonPath);
            var heroicLibrary = HeroicLibraryParser.LibraryParser(libraryJson, Platform);

            foreach (var entry in heroicLibrary)
            {
                libraryTitles.TryAdd(entry.AppName, entry.Title);
            }
        }
        catch (Exception ex)
        {
            _logger.HeroicLibraryReadFailure(Platform, gogLibraryJsonPath, ex);
            return Result<List<ScannedGame>>.Error("Couldn't read Heroic's gog_library.json",
                ErrorType.JsonParseFailure, ex);
        }

        if (libraryTitles.Count == 0)
        {
            _logger.HeroicLibraryEmpty(Platform, gogLibraryJsonPath);
            return Result<List<ScannedGame>>.Success([]);
        }

        foreach (var entry in installedGames)
        {
            try
            {
                if (entry.IsDlc) continue;

                if (string.IsNullOrEmpty(entry.AppName))
                {
                    _logger.HeroicAppNameNotFound(Platform, entry.InstallPath);
                    continue;
                }

                var installPath = GameScanHelper.NormalizePath(entry.InstallPath);

                if (string.IsNullOrEmpty(installPath))
                {
                    _logger.HeroicInstallPathNotFound(Platform, entry.AppName);
                    continue;
                }

                if (!libraryTitles.TryGetValue(entry.AppName, out var title))
                {
                    _logger.HeroicLibraryEntryNotFound(Platform, entry.AppName, gogLibraryJsonPath);
                    continue;
                }

                if (string.IsNullOrEmpty(title))
                {
                    _logger.HeroicGameNameNotFound(Platform, entry.AppName, entry.InstallPath);
                    continue;
                }

                games.Add(new ScannedGame(
                    title,
                    installPath,
                    Platform,
                    entry.AppName));
            }
            catch (Exception ex)
            {
                _logger.HeroicEntryScanFailure(Platform, entry.ToString(), ex);
            }
        }

        return Result<List<ScannedGame>>.Success(games);
    }
}
