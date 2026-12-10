// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Entities;
using System.Collections.Immutable;

namespace Restall.Application.Helpers;

public static class ScannedGameMerger
{
    public static ImmutableArray<Game> Merge(IEnumerable<Game> games) =>
    [
        ..games
            .GroupBy(g => g.InstallFolder, StringComparer.OrdinalIgnoreCase)
            .SelectMany(s => s.GroupBy(g => g.ExecutablePath,
                StringComparer.OrdinalIgnoreCase))
            .Select(g => g.OrderByDescending(x => x.PlatformId != null).First())
    ];
}
