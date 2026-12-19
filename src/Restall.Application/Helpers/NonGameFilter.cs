// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Application.Helpers;

public static class NonGameFilter
{
    private static readonly string[] s_nonGameKeyWords =
    [
        "Proton",
        "Steam Linux Runtime",
        "Steamworks Common Redistributables",
        "Exodus SDK",
        "DotNET",
        "__Installer",
        "_CommonRedist",
        "UE_",
        "Lossless Scaling",
        "SteamVR",
        "DigitalCompanion",
        "Demo",
        "Beta",
        "Playtest",
        "Dedicated Server"
    ];

    private static readonly string[] s_nonGameSuffixes =
    [
        "Demo",
        "Beta",
        "Playtest",
        "Dedicated Server"
    ];

    public static bool NonGame(string name) =>
    s_nonGameKeyWords.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase)) ||
    s_nonGameSuffixes.Any(s => name.EndsWith(s, StringComparison.OrdinalIgnoreCase));
}
