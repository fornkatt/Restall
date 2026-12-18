// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Application.Texts;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Collections.Immutable;
using System.Diagnostics;

namespace Restall.Application.Helpers;

internal static class ReShadeFilenameRecommender
{
    private const GraphicsApiFamily DefaultGraphicsApiFamily = GraphicsApiFamily.Dxgi;

    private static readonly ImmutableArray<ReShadeFilenameOption> s_apiOptions =
    [
        CreateApiOption(ReShadeTexts.DirectX10To12Label, GraphicsApiFamily.Dxgi, null),
        CreateApiOption(ReShadeTexts.DirectX9Label, GraphicsApiFamily.D3D9, null),
        CreateApiOption(ReShadeTexts.OpenGLLabel, GraphicsApiFamily.OpenGL, GetOpenGLNotice())
    ];

    private static readonly ImmutableArray<ReShadeFilenameOption> s_advancedOptions =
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

    internal static ReShadeFilenameRecommendation Recommend(ReShade? installedReShade,
        GraphicsApiFamily? detectedGraphicsApiFamily, WebLink? lookupLink)
    {
        if (installedReShade is not null)
            return GetInstalledRecommendation(installedReShade);

        var defaultOption = GetApiOption(DefaultGraphicsApiFamily);

        return detectedGraphicsApiFamily switch
        {
            null =>
                CreateListedRecommendation(defaultOption,
                    ReShadeTexts.GetNotDetectedHintText(defaultOption.Label), lookupLink),
            GraphicsApiFamily.Dxgi or GraphicsApiFamily.D3D9 or GraphicsApiFamily.OpenGL =>
                GetDetectedRecommendation(detectedGraphicsApiFamily.Value),
            GraphicsApiFamily.D3D8 =>
                CreateListedRecommendation(GetApiOption(GraphicsApiFamily.D3D9), ReShadeTexts.D3D8HintText,
                    null),
            GraphicsApiFamily.Vulkan =>
                CreateListedRecommendation(defaultOption, ReShadeTexts.VulkanHintText, null),
            _ => throw new UnreachableException($"No ReShade filename recommendation for graphics API family " +
                                                $"\"{detectedGraphicsApiFamily}\"")
        };
    }

    private static ReShadeFilenameRecommendation GetDetectedRecommendation(GraphicsApiFamily detectedApiFamily)
    {
        var detectedOption = GetApiOption(detectedApiFamily);

        return CreateListedRecommendation(detectedOption, ReShadeTexts.GetDetectedHintText(detectedOption.Label), null);
    }

    private static ReShadeFilenameRecommendation GetInstalledRecommendation(ReShade installedReShade)
    {
        var installedFilename = installedReShade.SelectedFilename;
        var hintText = ReShadeTexts.GetInstalledHintText(installedFilename);

        var listedApiOption = s_apiOptions
            .FirstOrDefault(option => option.GetFilename(installedReShade.Arch) == installedFilename);
        var listedAdvancedOption = s_advancedOptions
            .FirstOrDefault(option => option.GetFilename(installedReShade.Arch) == installedFilename);

        if (listedApiOption is not null)
            return CreateListedRecommendation(listedApiOption, hintText, null);

        if (listedAdvancedOption is not null)
            return CreateListedRecommendation(listedAdvancedOption, hintText, null);

        var installedOption =
            new ReShadeFilenameOption(ReShadeTexts.InstalledFileLabel, installedFilename, installedFilename, null);

        return new ReShadeFilenameRecommendation(installedOption, hintText, null,
            s_apiOptions, [installedOption, .. s_advancedOptions]);
    }

    private static ReShadeFilenameRecommendation CreateListedRecommendation(ReShadeFilenameOption listedOption,
        string hintText, WebLink? lookupLink) =>
        new(listedOption, hintText, lookupLink, s_apiOptions,
            s_advancedOptions);

    private static ReShadeFilenameOption GetApiOption(GraphicsApiFamily apiFamily)
    {
        var proxyFilename = ReShade.GetProxyFilename(apiFamily);

        return s_apiOptions.Single(option => option.Filename64Bit == proxyFilename);
    }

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
