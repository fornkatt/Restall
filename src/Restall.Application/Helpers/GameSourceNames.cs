// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;

namespace Restall.Application.Helpers;

public static class GameSourceNames
{
    public static string GetDisplayName(GameSource source) => source switch
    {
        GameSource.Steam => "Steam",
        GameSource.Heroic => "Heroic Games Launcher",
        GameSource.EpicGamesLauncher => "Epic Games Launcher",
        GameSource.GOGGalaxy => "GOG Galaxy",
        GameSource.EAApp => "EA app",
        GameSource.UbisoftConnect => "Ubisoft Connect",
        GameSource.XboxApp => "Xbox app",
        GameSource.CustomFolders => "Custom folders",
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, null)

    };
}
