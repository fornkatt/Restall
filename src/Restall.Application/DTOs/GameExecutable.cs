// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common;
using Restall.Domain.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Application.DTOs;

public sealed record GameExecutable(
    string Filename,
    Architecture Architecture,
    ImmutableArray<GraphicsLibrary> ImportedGraphicsLibraries,
    ImmutableArray<GraphicsLibrary> GraphicsLibrariesNamedInFile)
{
    public bool ImportsGraphicsLibrary => !ImportedGraphicsLibraries.IsEmpty;
}
