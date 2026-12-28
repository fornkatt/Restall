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
using Restall.Infrastructure.Scanners.Parsers;
using System.Collections.Immutable;


namespace Restall.Infrastructure.Scanners;

internal sealed partial class XboxScanner : IGameScanner
{
    private const string PackagesKeyPath = @"SOFTWARE\Microsoft\GamingServices\PackageRepository\Root";
    private const string RootValueName = "Root";
    private const string GameConfigFileName = "MicrosoftGame.config";

    private readonly ILogger<XboxScanner> _logger;
    private readonly IRegistryReader _registryReader;

    public XboxScanner(
        ILogger<XboxScanner> logger,
        IRegistryReader registryReader
    )
    {
        _logger = logger;
        _registryReader = registryReader;
    }

    public GameSource Source => GameSource.XboxApp;

    public SourceAvailability CheckAvailability()
    {
        var keyResult = _registryReader.ReadLocalMachineKey(PackagesKeyPath);
        if (!keyResult.IsSuccess)
            return keyResult.ErrorType is ErrorType.PermissionDenied
                ? SourceAvailability.AccessDenied(PackagesKeyPath, keyResult.Exception!)
                : SourceAvailability.Found(PackagesKeyPath);
        return keyResult.Value is null
            ? SourceAvailability.NotFound(PackagesKeyPath)
            : SourceAvailability.Found(PackagesKeyPath);
    }

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanXboxLibrary, cancellationToken);

    private const Game.Platform Platform = Game.Platform.Xbox;


    private Result<ImmutableArray<ScannedGame>> ScanXboxLibrary()
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        var keyResult = _registryReader.ReadLocalMachineKey(PackagesKeyPath);
        if (!keyResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(keyResult.Message, keyResult.ErrorType,
                keyResult.Exception);
        if (keyResult.Value is null)
            return Result<ImmutableArray<ScannedGame>>.Success([]);


        foreach (var gameKey in keyResult.Value.SubKeys.SelectMany(k => k.SubKeys))
        {
            var packageRoot = GameScanHelper.NormalizePath(
                gameKey.StringValues.GetValueOrDefault(RootValueName)?.Replace(@"\\?\", string.Empty));
            if (packageRoot is null)
            {
                continue;
            }

            var linkResult = FileSystemHelper.ResolveLink(packageRoot);
            if (linkResult.ErrorType is ErrorType.DirectoryNotFound) continue;
            if (!linkResult.IsSuccess)
            {
                LogXboxGameFolderResolveFailure(packageRoot, linkResult.Exception!);
                skippedCount++;
                continue;
            }

            var contentDir = GameScanHelper.NormalizePath(linkResult.Value)!;
            var configPath = Path.Combine(contentDir, GameConfigFileName);
            var configTextResult = FileSystemHelper.ReadAllText(configPath);
            if (configTextResult.ErrorType is ErrorType.FileNotFound)
            {
                LogXboxGameConfigNotFound(gameKey.Name, configPath);
                continue;
            }

            if (!configTextResult.IsSuccess)
            {
                LogXboxGameConfigReadFailure(configPath, configTextResult.Exception!);
                skippedCount++;
                continue;
            }

            var configResult = MicrosoftGameConfigParser.ConfigParser(configTextResult.Value!);
            if (!configResult.IsSuccess)
            {
                LogXboxGameConfigParseFailure(configPath, configResult.Exception!);
                skippedCount++;
                continue;
            }

            var config = configResult.Value!;
            if (string.IsNullOrWhiteSpace(config.Name))
            {
                LogXboxGameNameNotFound(contentDir);
                skippedCount++;
                continue;
            }

            games.Add(new ScannedGame(
                config.Name,
                contentDir,
                Platform,
                config.StoreId,
                KnownExecutableFolder: contentDir
            ));
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);
        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }
}
