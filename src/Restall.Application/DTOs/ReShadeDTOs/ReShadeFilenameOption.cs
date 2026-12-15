// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Collections.Immutable;
using System.Diagnostics;

namespace Restall.Application.DTOs.ReShadeDTOs;

public sealed record ReShadeFilenameOption(
    string Label,
    string Filename,
    string? Notice = null)
{
    private const string OpenGLLinuxNotice = "On Linux, add WINEDLLOVERRIDES=\"opengl32=n,b\" to the launch options " +
                                             "(add \"%command%\" to the end for Steam), or ReShade will not load.";

    public static readonly ImmutableArray<ReShadeFilenameOption> ApiOptions =
    [
        CreateApiOption("DirectX 10/11/12", GraphicsApiFamily.Dxgi, null),
        CreateApiOption("DirectX 9", GraphicsApiFamily.D3D9, null),
        CreateApiOption("OpenGL", GraphicsApiFamily.OpenGL, GetOpenGLNotice())
    ];

    public static readonly ImmutableArray<ReShadeFilenameOption> AdvancedOptions =
    [
        new("DirectX 12 only", ReShade.D3D12Filename),
        new("DirectX 11 only", ReShade.D3D11Filename),
        new("DirectX 10 only", ReShade.D3D10Filename),
        new("External loader, 64-bit", ReShade.GetOriginalFilename(Architecture.X64)),
        new("External loader, 32-bit", ReShade.GetOriginalFilename(Architecture.X32)),
        new("ASI loader, 64-bit", ReShade.GetAsiFilename(Architecture.X64)),
        new("ASI loader, 32-bit", ReShade.GetAsiFilename(Architecture.X32))
    ];

    private static ReShadeFilenameOption CreateApiOption(string label, GraphicsApiFamily apiFamily, string? notice)
    {
        var filename = ReShade.GetProxyFilename(apiFamily) ?? throw new UnreachableException($"ReShade has no " +
            $"filename for graphics API family \"{apiFamily}\"");

        return new ReShadeFilenameOption(label, filename, notice);
    }

    private static string? GetOpenGLNotice() =>
        OperatingSystem.IsLinux()
            ? OpenGLLinuxNotice
            : null;
}
