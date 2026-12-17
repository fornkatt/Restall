// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Collections.Immutable;
using System.Diagnostics;

namespace Restall.Application.DTOs.ReShadeDTOs;

public sealed record ReShadeFilenameOption(
    string Label,
    string Filename64Bit,
    string Filename32Bit,
    string? Notice)
{
    private const string OpenGLLinuxNotice = "You might need to add WINEDLLOVERRIDES=\"opengl32=n,b\" to the launch " +
                                             "options (add \"%command%\" to the end for Steam), or ReShade may not " +
                                             "load.";

    public static readonly ImmutableArray<ReShadeFilenameOption> ApiOptions =
    [
        CreateApiOption("DirectX 10/11/12", GraphicsApiFamily.Dxgi, null),
        CreateApiOption("DirectX 9", GraphicsApiFamily.D3D9, null),
        CreateApiOption("OpenGL", GraphicsApiFamily.OpenGL, GetOpenGLNotice())
    ];

    public static readonly ImmutableArray<ReShadeFilenameOption> AdvancedOptions =
    [
        CreateSameFilenameOption("DirectX 12 only", ReShade.D3D12Filename, null),
        CreateSameFilenameOption("DirectX 11 only", ReShade.D3D11Filename, null),
        CreateSameFilenameOption("DirectX 10 only", ReShade.D3D10Filename, null),
        new("External loader",
            ReShade.GetOriginalFilename(Architecture.X64),
            ReShade.GetOriginalFilename(Architecture.X32),
            null),
        new("ASI loader", ReShade.GetAsiFilename(Architecture.X64),
            ReShade.GetAsiFilename(Architecture.X32),
            null)
    ];

    public string GetFilename(Architecture architecture) => architecture switch
    {
        Architecture.X64 => Filename64Bit,
        Architecture.X32 => Filename32Bit,
        _ => throw new UnreachableException($"No ReShade filename for architecture \"{architecture}\"")
    };

    private static ReShadeFilenameOption CreateApiOption(string label, GraphicsApiFamily apiFamily, string? notice)
    {
        var filename = ReShade.GetProxyFilename(apiFamily) ?? throw new UnreachableException($"ReShade has no " +
            $"filename for graphics API family \"{apiFamily}\"");

        return CreateSameFilenameOption(label, filename, notice);
    }

    private static ReShadeFilenameOption CreateSameFilenameOption(string label, string filename, string? notice) =>
        new(label, filename, filename, notice);

    private static string? GetOpenGLNotice() =>
        OperatingSystem.IsLinux()
            ? OpenGLLinuxNotice
            : null;
}
