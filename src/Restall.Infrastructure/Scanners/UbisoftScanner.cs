// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Interfaces;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Scanners;

internal sealed partial class UbisoftScanner : IGameScanner
{
    private const string InstallsKeyPath = @"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs";
    private const string UninstallKeyPrefix =
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Uplay Install ";

    private const string DisplayNameValueName = "DisplayName";
    private const string InstallDirValueName = "InstallDir";

    private readonly ILogger<UbisoftScanner> _logger;
    private readonly IRegistryReader _registryReader;

    public UbisoftScanner(
        ILogger<UbisoftScanner> logger,
        IRegistryReader registryReader
    )
    {
        _logger = logger;
        _registryReader = registryReader;
    }

    public GameSource Source => GameSource.UbisoftConnect;

    public SourceAvailability CheckAvailability()
    {
        var keyResult = _registryReader.ReadLocalMachineKey(InstallsKeyPath);
        if (!keyResult.IsSuccess)
            return keyResult.ErrorType is ErrorType.PermissionDenied
                ? SourceAvailability.AccessDenied(InstallsKeyPath, keyResult.Exception!)
                : SourceAvailability.Found(InstallsKeyPath);
        return keyResult.Value is null
            ? SourceAvailability.NotFound(InstallsKeyPath)
            : SourceAvailability.Found(InstallsKeyPath);
    }

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanUbisoftLibrary, cancellationToken);

    private const Game.Platform Platform = Game.Platform.Ubisoft;

    private Result<ImmutableArray<ScannedGame>> ScanUbisoftLibrary()
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        var keyResult = _registryReader.ReadLocalMachineKey(InstallsKeyPath);

        if (!keyResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(keyResult.Message, keyResult.ErrorType,
                keyResult.Exception);
        if (keyResult.Value is null)
            return Result<ImmutableArray<ScannedGame>>.Success([]);

        foreach (var gameKey in keyResult.Value.SubKeys)
        {
            var installDir =
                GameScanHelper.NormalizePath(gameKey.StringValues.GetValueOrDefault(InstallDirValueName));

            if (string.IsNullOrEmpty(installDir))
            {
                LogUbisoftInstallDirectoryNotFound(gameKey.Name);
                skippedCount++;
                continue;
            }
            var name = ReadDisplayName(gameKey.Name) ?? Path.GetFileName(installDir);

            if (string.IsNullOrEmpty(name))
            {
                LogUbisoftGameDisplayNameEmpty(gameKey.Name);
                skippedCount++;
                continue;
            }

            var installPresence = GameScanHelper.GetPathAvailability(installDir).Presence;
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
                installDir,
                Platform,
                gameKey.Name));
        }
        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }
    private string? ReadDisplayName(string id) =>
        GameScanHelper.GetStringValue(_registryReader.ReadLocalMachineKey(UninstallKeyPrefix + id),
            DisplayNameValueName);
}
