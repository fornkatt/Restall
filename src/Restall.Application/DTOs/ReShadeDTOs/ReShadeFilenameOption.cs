// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using System.Diagnostics;

namespace Restall.Application.DTOs.ReShadeDTOs;

public sealed record ReShadeFilenameOption(
    string Label,
    string Filename64Bit,
    string Filename32Bit,
    string? Notice)
{
    public string GetFilename(Architecture architecture) => architecture switch
    {
        Architecture.X64 => Filename64Bit,
        Architecture.X32 => Filename32Bit,
        _ => throw new UnreachableException($"No ReShade filename for architecture \"{architecture}\"")
    };
}
