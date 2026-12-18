// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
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
    public static readonly ImmutableArray<ReShadeFilenameOption> ApiOptions =
    [
        CreateApiOption(ReShadeTexts.DirectX10To12Label, GraphicsApiFamily.Dxgi, null),
        CreateApiOption(ReShadeTexts.DirectX9Label, GraphicsApiFamily.D3D9, null),
        CreateApiOption(ReShadeTexts.OpenGLLabel, GraphicsApiFamily.OpenGL, GetOpenGLNotice())
    ];

    public static readonly ImmutableArray<ReShadeFilenameOption> AdvancedOptions =
    [
        CreateSameFilenameOption(ReShadeTexts.DirectX12OnlyLabel, ReShade.D3D12Filename, null),
        CreateSameFilenameOption(ReShadeTexts.DirectX11OnlyLabel, ReShade.D3D11Filename, null),
        CreateSameFilenameOption(ReShadeTexts.DirectX10OnlyLabel, ReShade.D3D10Filename, null),
        new(ReShadeTexts.ExternalLoaderLabel,
            ReShade.GetOriginalFilename(Architecture.X64),
            ReShade.GetOriginalFilename(Architecture.X32),
            null),
        new(ReShadeTexts.AsiLoaderLabel, ReShade.GetAsiFilename(Architecture.X64),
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
            ? ReShadeTexts.OpenGLLinuxNoticeText
            : null;
}
