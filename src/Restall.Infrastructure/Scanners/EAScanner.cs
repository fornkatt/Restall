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

internal sealed partial class EAScanner : IGameScanner
{
    private static readonly string[] s_publisherKeys = ["Full Circle", "Maxis", "Respawn", "Bioware"];
    private static readonly string[] s_registryViews = [@"SOFTWARE\", @"SOFTWARE\WOW6432Node\"];

    private static readonly string[] s_installDirValueNames =
        ["Install Dir", "InstallDir", "Install Directory"];

    private const string EADesktopKeyPath = @"SOFTWARE\WOW6432Node\Electronic Arts\EA Desktop";
    private const string InstallLocationValueName = "InstallLocation";
    private const string DisplayNameValueName = "DisplayName";

    private readonly ILogger<EAScanner> _logger;
    private readonly IRegistryReader _registryReader;

    public EAScanner(
        ILogger<EAScanner> logger,
        IRegistryReader registryReader
    )
    {
        _logger = logger;
        _registryReader = registryReader;
    }

    public GameSource Source => GameSource.EAApp;

    public SourceAvailability CheckAvailability()
    {
        var keyResult = _registryReader.ReadLocalMachineKey(EADesktopKeyPath);
        if (!keyResult.IsSuccess)
            return keyResult.ErrorType is ErrorType.PermissionDenied
                ? SourceAvailability.AccessDenied(EADesktopKeyPath, keyResult.Exception!)
                : SourceAvailability.Found(EADesktopKeyPath);
        var installLocation = GameScanHelper.NormalizePath(
            GameScanHelper.GetStringValue(keyResult, InstallLocationValueName));
        return installLocation is null
            ? SourceAvailability.NotFound(EADesktopKeyPath)
            : GameScanHelper.GetPathAvailability(installLocation);
    }

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanEA, cancellationToken);

    private const Game.Platform Platform = Game.Platform.EA;

    private Result<ImmutableArray<ScannedGame>> ScanEA()
    {
        List<ScannedGame> games = [];
        var entriesSkipped = false;
        foreach (var publisher in s_publisherKeys)
        {
            foreach (var view in s_registryViews)
            {
                var publisherResult = ScanEALibrary(view + publisher);
                if (!publisherResult.IsSuccess)
                {
                    LogEAScanFailure(view + publisher, publisherResult.Exception!);
                    entriesSkipped = true;
                    continue;
                }

                games.AddRange(publisherResult.Value);
                if (publisherResult.IsPartial)
                    entriesSkipped = true;
            }
        }

        if (entriesSkipped)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private Result<ImmutableArray<ScannedGame>> ScanEALibrary(string keyPath)
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        var keyResult = _registryReader.ReadLocalMachineKey(keyPath);
        if (!keyResult.IsSuccess)
        {
            return Result<ImmutableArray<ScannedGame>>.Error(keyResult.Message, keyResult.ErrorType,
                keyResult.Exception);
        }

        if (keyResult.Value is null)
            return Result<ImmutableArray<ScannedGame>>.Success([]);

        foreach (var gameKey in keyResult.Value.SubKeys)
        {
            var installDir = FindInstallDir(gameKey);

            if (installDir is null)
            {
                LogEAInstallPathNotFound(gameKey.Name, keyPath);
                continue;
            }

            var displayName = gameKey.StringValues.GetValueOrDefault(DisplayNameValueName);

            if (string.IsNullOrEmpty(displayName))
            {
                LogEAGameDisplayNameEmpty(gameKey.Name);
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
                displayName,
                installDir,
                Platform,
                gameKey.Name));
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private static string? FindInstallDir(RegistryKeySnapshot gameKey) =>
        s_installDirValueNames
            .Select(name => GameScanHelper.NormalizePath(gameKey.StringValues.GetValueOrDefault(name)))
            .FirstOrDefault(path => path is not null);
}
