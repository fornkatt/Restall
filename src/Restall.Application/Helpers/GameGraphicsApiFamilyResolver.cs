// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Domain.Common;
using Restall.Domain.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Application.Helpers;

internal static class GameGraphicsApiFamilyResolver
{
    internal static ImmutableArray<GameExecutable> GetExecutablesNeedingFileText(
        ImmutableArray<GameExecutable> executables) =>
        ResolveFromImports(executables) is not (GraphicsApiFamily.D3D9 or GraphicsApiFamily.Vulkan)
            ? []
            : executables;

    internal static bool NeedsGameDlls(ImmutableArray<GameExecutable> executables)
    {
        foreach (var executable in executables)
        {
            if (ContainsLibraryOtherThan(executable.ImportedGraphicsLibraries, GraphicsApiFamily.OpenGL))
                return false;
        }

        return true;
    }

    internal static ImmutableArray<GameDll> GetDllsNeedingFileText(ImmutableArray<GameDll> dlls) =>
        GetD3D9Dlls(dlls);

    internal static GraphicsApiFamily? Resolve(ImmutableArray<GameExecutable> executables, ImmutableArray<GameDll> dlls)
    {
        var importedApiFamily = ResolveFromImports(executables);

        return importedApiFamily switch
        {
            GraphicsApiFamily.D3D9 => ConfirmD3D9(executables),
            GraphicsApiFamily.Vulkan => ConfirmVulkan(executables),
            null => ResolveFromDlls(executables, dlls),
            _ => importedApiFamily
        };
    }

    internal static bool MayUseD3D9(ImmutableArray<GameExecutable> executables,
        ImmutableArray<GameDll> dlls)
    {
        foreach (var dll in GetConfirmedD3D9Dlls(executables, dlls))
        {
            if (dll.Architecture != Architecture.X32)
                return true;
        }

        return false;
    }

    private static GraphicsApiFamily? ResolveFromImports(ImmutableArray<GameExecutable> executables)
    {
        var gameExecutableCount = 0;
        var dxgiCount = 0;
        var d3d9Count = 0;
        var vulkanCount = 0;

        foreach (var executable in executables)
        {
            gameExecutableCount++;

            switch (GetApiFamily(executable))
            {
                case GraphicsApiFamily.Dxgi:
                    dxgiCount++;
                    break;
                case GraphicsApiFamily.D3D9:
                    d3d9Count++;
                    break;
                case GraphicsApiFamily.Vulkan:
                    vulkanCount++;
                    break;
            }
        }

        var onlyDxgiFound = dxgiCount > 0 && d3d9Count == 0 && vulkanCount == 0;
        var everyGameExecutableUsesD3D9 = d3d9Count > 0 && d3d9Count == gameExecutableCount;
        var everyGameExecutableUsesVulkan = vulkanCount > 0 && vulkanCount == gameExecutableCount;

        return (onlyDxgiFound, everyGameExecutableUsesD3D9, everyGameExecutableUsesVulkan) switch
        {
            (true, _, _) => GraphicsApiFamily.Dxgi,
            (_, true, _) => GraphicsApiFamily.D3D9,
            (_, _, true) => GraphicsApiFamily.Vulkan,
            _ => null
        };
    }

    private static GraphicsApiFamily? ConfirmD3D9(ImmutableArray<GameExecutable> executables)
    {
        foreach (var executable in executables)
        {
            if (executable.GraphicsLibrariesNamedInFile is not { Length: > 0 } namedLibraries
                || ContainsLibraryOf(namedLibraries, GraphicsApiFamily.Dxgi))
                return null;
        }

        return GraphicsApiFamily.D3D9;
    }

    private static GraphicsApiFamily? ConfirmVulkan(ImmutableArray<GameExecutable> executables)
    {
        foreach (var executable in executables)
        {
            if (executable.GraphicsLibrariesNamedInFile is not { Length: > 0 } namedLibraries
                || ContainsLibraryOtherThan(namedLibraries, GraphicsApiFamily.Vulkan))
                return null;
        }

        return GraphicsApiFamily.Vulkan;
    }

    private static GraphicsApiFamily? ResolveFromDlls(ImmutableArray<GameExecutable> executables,
        ImmutableArray<GameDll> dlls)
    {
        var confirmedD3D9Dlls = GetConfirmedD3D9Dlls(executables, dlls);

        if (confirmedD3D9Dlls.IsEmpty)
            return null;

        foreach (var dll in confirmedD3D9Dlls)
        {
            if (dll.Architecture != Architecture.X32)
                return null;
        }

        return GraphicsApiFamily.D3D9;
    }

    private static ImmutableArray<GameDll> GetConfirmedD3D9Dlls(ImmutableArray<GameExecutable> executables,
        ImmutableArray<GameDll> dlls)
    {
        if (!NeedsGameDlls(executables))
            return [];

        var d3d9Dlls = GetD3D9Dlls(dlls);

        foreach (var dll in d3d9Dlls)
        {
            if (dll.GraphicsLibrariesNamedInFile is not { Length: > 0 } namedLibraries
                || ContainsLibraryOf(namedLibraries, GraphicsApiFamily.Dxgi))
                return [];
        }

        return d3d9Dlls;
    }

    private static ImmutableArray<GameDll> GetD3D9Dlls(ImmutableArray<GameDll> dlls)
    {
        var d3d9Dlls = ImmutableArray.CreateBuilder<GameDll>();

        foreach (var dll in dlls)
        {
            if (IsNamedLikeGraphicsLibrary(dll.Filename))
                continue;

            var importedLibraries = dll.ImportedGraphicsLibraries;

            if (ContainsLibraryOf(importedLibraries, GraphicsApiFamily.Dxgi)
                || ContainsLibraryOf(importedLibraries, GraphicsApiFamily.D3D8))
                return [];
            if (!ContainsLibraryOf(importedLibraries, GraphicsApiFamily.D3D9))
                continue;

            d3d9Dlls.Add(dll);
        }

        return d3d9Dlls.DrainToImmutable();
    }

    private static bool IsNamedLikeGraphicsLibrary(string filename)
    {
        foreach (var graphicsLibrary in GraphicsLibrary.All)
        {
            if (string.Equals(graphicsLibrary.Filename, filename, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static GraphicsApiFamily? GetApiFamily(GameExecutable executable)
    {
        var importedLibraries = executable.ImportedGraphicsLibraries;
        var importsDxgi = ContainsLibraryOf(importedLibraries, GraphicsApiFamily.Dxgi);
        var importsD3D9 = ContainsLibraryOf(importedLibraries, GraphicsApiFamily.D3D9);
        var importsD3D8 = ContainsLibraryOf(importedLibraries, GraphicsApiFamily.D3D8);
        var importsVulkan = ContainsLibraryOf(importedLibraries, GraphicsApiFamily.Vulkan);

        return (importsDxgi, importsD3D9, importsD3D8, importsVulkan) switch
        {
            (true, _, _, _) => GraphicsApiFamily.Dxgi,
            (false, true, false, false) => GraphicsApiFamily.D3D9,
            (false, false, false, true) => GraphicsApiFamily.Vulkan,
            _ => null
        };
    }

    private static bool ContainsLibraryOf(ImmutableArray<GraphicsLibrary> graphicsLibraries,
        GraphicsApiFamily apiFamily)
    {
        foreach (var graphicsLibrary in graphicsLibraries)
        {
            if (graphicsLibrary.ApiFamily == apiFamily)
                return true;
        }

        return false;
    }

    private static bool ContainsLibraryOtherThan(ImmutableArray<GraphicsLibrary> graphicsLibraries,
        GraphicsApiFamily apiFamily)
    {
        foreach (var graphicsLibrary in graphicsLibraries)
        {
            if (graphicsLibrary.ApiFamily != apiFamily)
                return true;
        }

        return false;
    }
}
