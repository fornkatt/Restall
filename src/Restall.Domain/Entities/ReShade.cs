// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using System.Diagnostics;

namespace Restall.Domain.Entities;

public sealed class ReShade
{
    public enum Branch { Unknown, Stable, Nightly, RenoDX }

    public const string DxgiFilename = "dxgi.dll";
    public const string D3D9Filename = "d3d9.dll";
    public const string OpenGLFilename = "opengl32.dll";
    public const string D3D10Filename = "d3d10.dll";
    public const string D3D11Filename = "d3d11.dll";
    public const string D3D12Filename = "d3d12.dll";

    public Architecture Arch { get; set; } = Architecture.X64;

    public Branch BranchName { get; set; } = Branch.Unknown;
    public string OriginalFileName => GetOriginalFilename(Arch);
    public string SelectedFilename { get; set; } = string.Empty;
    public string? Version { get; set; }

    public static string? GetProxyFilename(GraphicsApiFamily apiFamily) => apiFamily switch
    {
        GraphicsApiFamily.Dxgi => DxgiFilename,
        GraphicsApiFamily.D3D9 => D3D9Filename,
        GraphicsApiFamily.OpenGL => OpenGLFilename,
        GraphicsApiFamily.D3D8 or GraphicsApiFamily.Vulkan => null,
        _ => throw new UnreachableException($"No ReShade filename rule for graphics API family \"{apiFamily}\"")
    };

    public static string GetOriginalFilename(Architecture architecture) =>
        $"ReShade{(int)architecture}.dll";

    public static string GetAsiFilename(Architecture architecture) =>
        $"ReShade{(int)architecture}.asi";

    public static string GetInstallerFilename(string version) =>
        $"ReShade_Setup_{version}_Addon.exe";
}
