// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.GameScanDTOs;
using System.Collections.Immutable;

namespace Restall.Application.Helpers;

public static class ScannedGameMerger
{
    public static ImmutableArray<ScannedGame> Merge(IEnumerable<ScannedGame> games) =>
    [
        ..games
            .GroupBy(g => g.InstallFolder, StringComparer.OrdinalIgnoreCase)
            .SelectMany(s => s.GroupBy(g => g.ExecutableFolderHint,
                StringComparer.OrdinalIgnoreCase))
            .Select(g => g.OrderByDescending(x => x.PlatformId != null).First())
    ];
}
