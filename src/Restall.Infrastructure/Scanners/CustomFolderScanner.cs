// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Scanners;

/// <summary>
/// Changes: GameScannerOrchestrator calls <see cref="CheckAvailability"/> first and only calls
/// A root that is missing is being skipped or can't be read is being ignored.
/// <br/>
/// <br/>
/// GetDirectories in FileSystemHelper. turns the expected file system exceptions into a <c>Result</c>
/// </summary>
internal sealed partial class CustomFolderScanner : IGameScanner
{
    private readonly ICustomGameFolderProvider _folderProvider;
    private readonly ILogger<CustomFolderScanner> _logger;

    public CustomFolderScanner(ICustomGameFolderProvider folderProvider, ILogger<CustomFolderScanner> logger)
    {
        _folderProvider = folderProvider;
        _logger = logger;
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
                skippedCount++;
                continue;
            }

            foreach (var sub in Directory.EnumerateDirectories(root))
            {
                var name = Path.GetFileName(sub);
                if (NonGameFilter.NonGame(name)) continue;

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
