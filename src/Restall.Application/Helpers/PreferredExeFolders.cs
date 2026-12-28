// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.Immutable;

namespace Restall.Application.Helpers;

public static class PreferredExeFolders
{
    public static readonly ImmutableArray<string> Subfolders =
    [
        Path.Combine("bin", "x64_dx12"),
        Path.Combine("bin", "x64"),
        Path.Combine("bin", "x86"),
        Path.Combine("bin", "win64"),
        Path.Combine("bin", "Win64_Shipping_Client"),
        "bin"

    ];
}
