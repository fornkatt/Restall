// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using System.Collections.Immutable;
using System.Runtime.Versioning;


namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
internal sealed partial class GOGScanner : IGameScanner
{
    private readonly ILogger<GOGScanner> _logger;


    public GOGScanner(
        ILogger<GOGScanner> logger)
    {
        _logger = logger;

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

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);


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

}
