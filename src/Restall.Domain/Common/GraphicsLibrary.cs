// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Domain.Common;

public sealed record GraphicsLibrary(string Filename, GraphicsApiFamily ApiFamily)
{
    public static readonly ImmutableArray<GraphicsLibrary> All =
    [
        new("d3d8.dll", GraphicsApiFamily.D3D8),
        new("d3d9.dll", GraphicsApiFamily.D3D9),
        new("d3d10.dll", GraphicsApiFamily.Dxgi),
        new("d3d10_1.dll", GraphicsApiFamily.Dxgi),
        new("d3d11.dll", GraphicsApiFamily.Dxgi),
        new("d3d12.dll", GraphicsApiFamily.Dxgi),
        new("dxgi.dll", GraphicsApiFamily.Dxgi),
        new("opengl32.dll", GraphicsApiFamily.OpenGL),
        new("vulkan-1.dll", GraphicsApiFamily.Vulkan)
    ];
}
