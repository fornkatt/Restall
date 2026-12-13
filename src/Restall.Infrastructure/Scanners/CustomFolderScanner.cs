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

namespace Restall.Infrastructure.Scanners;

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
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();
    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanCustomFolders, cancellationToken);

    private const Game.Platform Platform = Game.Platform.Custom;

    private Result<ImmutableArray<ScannedGame>> ScanCustomFolders()
    {
        List<ScannedGame> games = [];

        foreach (var root in _folderProvider.GetFolders())
        {
            if (!Directory.Exists(root))
            {
                LogCustomGameFolderNotFound(root);
                continue;
            }

            foreach (var sub in Directory.EnumerateDirectories(root))
            {
                var name = Path.GetFileName(sub);
                if (GameScanHelper.NonGame(name)) continue;

                games.Add(new ScannedGame(name,
                    sub,
                    Platform,
                    null));
            }
        }

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

}
