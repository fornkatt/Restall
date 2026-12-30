// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.ManifestDTOs;

namespace Restall.Application.Helpers;

public static class PreferredExeFolders
{
    public static readonly PreferredExeFolderRules Default = new([
        Path.Combine("bin", "x64_dx12"),
        Path.Combine("bin", "x64"),
        Path.Combine("bin", "x86"),
        Path.Combine("bin", "win64"),
        Path.Combine("bin", "Win64_Shipping_Client"),
        "bin"
    ]);
}
