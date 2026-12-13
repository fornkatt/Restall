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
using System.Text.Json;


namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
internal sealed partial class EpicScanner : IGameScanner
{
    private readonly ILogger<EpicScanner> _logger;
    private readonly IPathService _pathService;

    public EpicScanner(
        ILogger<EpicScanner> logger,
        IPathService pathService)
    {
        _logger = logger;
        _pathService = pathService;
    }


    public GameSource Source => GameSource.EpicGamesLauncher;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanEpic, cancellationToken);


    private const Game.Platform Platform = Game.Platform.Epic;

    private Result<ImmutableArray<ScannedGame>> ScanEpic()
    {
        List<ScannedGame> games = [];
        var epicInstalledPath = _pathService.GetEpicInstallPath();
        if (OperatingSystem.IsWindows() && Directory.Exists(epicInstalledPath))
            games.AddRange(ScanEpicLibrary(epicInstalledPath));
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

    private List<ScannedGame> ScanEpicLibrary(string manifestDir)
    {
        List<ScannedGame> games = [];

        foreach (var file in Directory.GetFiles(manifestDir, "*.item"))
        {
            var item = Path.GetFileNameWithoutExtension(file);

            try
            {
                var json = File.ReadAllText(file);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var name = GameScanHelper.ReadJsonString(root, "DisplayName");
                var rootPath = GameScanHelper.ReadJsonString(root, "InstallLocation");
                var appName = GameScanHelper.ReadJsonString(root, "AppName");


                if (string.IsNullOrEmpty(name))
                {
                    LogEpicGameNameNotFound(file, item);
                    continue;
                }

                var installPath = GameScanHelper.NormalizePath(rootPath);

                if (string.IsNullOrEmpty(installPath))
                {
                    LogEpicGameInstallPathNotFound(name, item);
                    continue;
                }

                if (!Directory.Exists(installPath))
                {
                    LogEpicGameInstallFolderNotFound(installPath, name, item);
                    continue;
                }

                if (GameScanHelper.NonGame(installPath)) continue;

                games.Add(new ScannedGame(
                    name,
                    installPath,
                    Platform,
                    appName
                ));
            }
            catch (Exception ex)
            {
                LogEpicManifestScanFailure(file, ex);
            }
        }

        return games;
    }

    private Result<List<ScannedGame>> ScanHeroicLibrary()
    {
        var games = new List<ScannedGame>();
        var installedJsonPath = _pathService.GetHeroicInstalledPath(Platform);
        var epicLibraryJsonPath = _pathService.GetHeroicStoreCache(Platform, "legendary_library.json");

        if (!File.Exists(installedJsonPath) || !File.Exists(epicLibraryJsonPath))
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
            var libraryJson = File.ReadAllText(epicLibraryJsonPath);
            var heroicLibrary = HeroicLibraryParser.LibraryParser(libraryJson, Platform);

            foreach (var entry in heroicLibrary)
            {
                libraryTitles.TryAdd(entry.AppName, entry.Title);
            }
        }
        catch (Exception ex)
        {
            _logger.HeroicLibraryReadFailure(Platform, epicLibraryJsonPath, ex);
            return Result<List<ScannedGame>>.Error("Couldn't read Heroic's legendary_library.json",
                ErrorType.JsonParseFailure, ex);
        }

        if (libraryTitles.Count == 0)
        {
            _logger.HeroicLibraryEmpty(Platform, epicLibraryJsonPath);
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
                    _logger.HeroicLibraryEntryNotFound(Platform, entry.AppName, epicLibraryJsonPath);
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
                    entry.AppName
                ));
            }
            catch (Exception ex)
            {
                _logger.HeroicEntryScanFailure(Platform, entry.ToString(), ex);
            }
        }

        return Result<List<ScannedGame>>.Success(games);
    }
}
