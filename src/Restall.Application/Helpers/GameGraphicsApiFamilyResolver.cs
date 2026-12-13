// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Domain.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Application.Helpers;

internal static class GameGraphicsApiFamilyResolver
{
    internal static GraphicsApiFamily? Resolve(ImmutableArray<GameExecutable> executables)
    {
        var gameExecutableCount = 0;
        var dxgiCount = 0;
        var d3d9Count = 0;

        foreach (var executable in executables)
        {
            if (GameExecutableFilter.NonGameExecutable(executable))
                continue;

            gameExecutableCount++;

            switch (GetApiFamily(executable))
            {
                case GraphicsApiFamily.Dxgi:
                    dxgiCount++;
                    break;
                case GraphicsApiFamily.D3D9:
                    d3d9Count++;
                    break;
            }
        }

        var onlyDxgiFound = dxgiCount > 0 && d3d9Count == 0;
        var everyGameExecutableUsesD3D9 = d3d9Count > 0 && d3d9Count == gameExecutableCount;

        return (onlyDxgiFound, everyGameExecutableUsesD3D9) switch
        {
            (true, _) => GraphicsApiFamily.Dxgi,
            (_, true) => GraphicsApiFamily.D3D9,
            _ => null
        };
    }

    private static GraphicsApiFamily? GetApiFamily(GameExecutable executable)
    {
        var importsDxgi = ImportsLibraryOf(executable, GraphicsApiFamily.Dxgi);
        var importsD3D9 = ImportsLibraryOf(executable, GraphicsApiFamily.D3D9);
        var importsOtherRenderer = ImportsLibraryOf(executable, GraphicsApiFamily.D3D8)
                                   || ImportsLibraryOf(executable, GraphicsApiFamily.Vulkan);

        return (importsDxgi, importsD3D9, importsOtherRenderer) switch
        {
            (true, _, _) => GraphicsApiFamily.Dxgi,
            (false, true, false) => GraphicsApiFamily.D3D9,
            _ => null
        };
    }

    private static bool ImportsLibraryOf(GameExecutable executable, GraphicsApiFamily apiFamily)
    {
        foreach (var graphicsLibrary in executable.ImportedGraphicsLibraries)
        {
            if (graphicsLibrary.ApiFamily == apiFamily)
                return true;
        }

        return false;
    }
}
