// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;


namespace Restall.Infrastructure.Scanners.Common;

internal static class GameExpander
{
    internal static IEnumerable<ScannedGame> ExpandCollection(ScannedGame game)
    {
        var collection = GameCollectionCatalog.Find(game.Name);

        if (collection is null)
            return [game];

        return collection.Parts.Select(part => game with
        {
            Name = $"{game.Name} - {part.DisplaySuffix}",
            ExecutableFolderHint = collection.BuildExecutablePath(game.InstallFolder, part)
        });
    }
}
