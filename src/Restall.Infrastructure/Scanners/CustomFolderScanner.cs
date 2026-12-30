// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Stores;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Scanners;

/// <summary>
/// GameScannerOrchestrator calls "CheckAvailability" first, and only calls
/// <br/>
/// A missing folder is ignored. A folder that can't be read is skipped, which makes the result Partial.
/// </summary>

internal sealed partial class CustomFolderScanner : IGameScanner
{
    private readonly ICustomGameFolderProvider _folderProvider;
    private readonly ILogger<CustomFolderScanner> _logger;
    private readonly GameManifestCatalog _gameManifestCatalog;

    public CustomFolderScanner(
        ICustomGameFolderProvider folderProvider,
        ILogger<CustomFolderScanner> logger,
        GameManifestCatalog gameManifestCatalog)
    {
        _folderProvider = folderProvider;
        _logger = logger;
        _gameManifestCatalog = gameManifestCatalog;
    }

    public GameSource Source => GameSource.CustomFolders;

    public SourceAvailability CheckAvailability() =>
        _folderProvider.GetFolders().Count > 0
            ? SourceAvailability.Found()
            : SourceAvailability.NotFound();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanCustomFolders, cancellationToken);

    private const Game.Platform Platform = Game.Platform.Custom;

    private Result<ImmutableArray<ScannedGame>> ScanCustomFolders()
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        foreach (var root in _folderProvider.GetFolders())
        {
            var subFoldersResult = FileSystemHelper.GetDirectories(root);
            if (subFoldersResult.ErrorType is ErrorType.DirectoryNotFound)
            {
                LogCustomGameFolderNotFound(root);
                continue;
            }

            if (!subFoldersResult.IsSuccess)
            {
                LogCustomGameFolderReadFailure(root, subFoldersResult.Exception!);
                skippedCount++;
                continue;
            }

            foreach (var sub in subFoldersResult.Value!)
            {
                var name = Path.GetFileName(sub);
                if (NonGameFilter.NonGame(name, _gameManifestCatalog.NonGameRules)) continue;

                games.Add(new ScannedGame(name,
                    sub,
                    Platform,
                    null));
            }
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }
}
