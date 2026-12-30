// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.ManifestDTOs;

namespace Restall.Application.Helpers;

public static class NonGameFilter
{
    public static readonly NonGameRules Default = new(
        [
            "Proton",
            "Steam Linux Runtime",
            "Steamworks Common Redistributables",
            "DotNET",
            "__Installer",
            "_CommonRedist",
            "UE_",
            "Lossless Scaling",
            "SteamVR",
            "DigitalCompanion"
        ],
        [
            "Demo",
            "Beta",
            "Playtest",
            "Dedicated Server",
            "SDK"
        ]
    );

    public static bool NonGame(string name, NonGameRules rules) =>
        rules.Keywords.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase)) ||
        rules.Suffixes.Any(s => name.EndsWith(s, StringComparison.OrdinalIgnoreCase));
}
