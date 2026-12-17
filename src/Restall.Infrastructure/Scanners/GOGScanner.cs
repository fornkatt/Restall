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
using Restall.Infrastructure.Interfaces;
using System.Collections.Immutable;



namespace Restall.Infrastructure.Scanners;

internal sealed partial class GOGScanner : IGameScanner
{
    private const string GamesKeyPath = @"SOFTWARE\GOG.com\Games";
    private const string Wow6432NodePath = @"SOFTWARE\WOW6432Node\GOG.com\Games";

    private const string GameName = "gameName";
    private const string GamePath = "path";
    private const string DependsOn = "dependsOn";

    private readonly ILogger<GOGScanner> _logger;
    private readonly IRegistryReader _registryReader;

    public GOGScanner(
        ILogger<GOGScanner> logger,
        IRegistryReader registryReader)
    {
        _logger = logger;
        _registryReader = registryReader;
    }

    public GameSource Source => GameSource.GOGGalaxy;
    public SourceAvailability CheckAvailability()
    {
        var keyResult = ReadGamesKey();
        if (!keyResult.IsSuccess)
            return keyResult.ErrorType is ErrorType.PermissionDenied
                ? SourceAvailability.AccessDenied(GamesKeyPath, keyResult.Exception!)
                : SourceAvailability.Found(GamesKeyPath);
        return keyResult.Value is null
            ? SourceAvailability.NotFound(GamesKeyPath)
            : SourceAvailability.Found(GamesKeyPath);
    }

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanGOGLibrary, cancellationToken);

    private const Game.Platform Platform = Game.Platform.GOG;

    private Result<ImmutableArray<ScannedGame>> ScanGOGLibrary()
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        var keyResult = ReadGamesKey();
        if (!keyResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(keyResult.Message, keyResult.ErrorType,
                keyResult.Exception);
        if (keyResult.Value is null)
            return Result<ImmutableArray<ScannedGame>>.Success([]);

        foreach (var gameKey in keyResult.Value.SubKeys)
        {
            var values = gameKey.StringValues;
            var name = values.GetValueOrDefault(GameName);
            var path = values.GetValueOrDefault(GamePath);
            var isDlc = !string.IsNullOrEmpty(values.GetValueOrDefault(DependsOn));

            if (isDlc) continue;

            if (string.IsNullOrEmpty(name))
            {
                LogGOGGameDisplayNameEmpty(gameKey.Name);
                skippedCount++;
                continue;
            }

            var installPath = GameScanHelper.NormalizePath(path);
            if (string.IsNullOrEmpty(installPath))
            {
                skippedCount++;
                LogGOGInstallPathNotFound(name, gameKey.Name);
                continue;
            }

            var installPresence = GameScanHelper.GetPathAvailability(installPath).Presence;
            if (installPresence is SourcePresence.NotFound)
            {
                continue;
            }
            if (installPresence is SourcePresence.AccessDenied)
            {
                skippedCount++;
                continue;
            }

            games.Add(new ScannedGame(
                name,
                installPath,
                Platform,
                gameKey.Name));
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);

    }
    private Result<RegistryKeySnapshot?> ReadGamesKey()
    {
        var keyResult = _registryReader.ReadLocalMachineKey(GamesKeyPath);
        if (keyResult.IsSuccess && keyResult.Value is null)
            return _registryReader.ReadLocalMachineKey(Wow6432NodePath);
        return keyResult;
    }
}
