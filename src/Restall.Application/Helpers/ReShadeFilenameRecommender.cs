// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs;
using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Diagnostics;

namespace Restall.Application.Helpers;

internal static class ReShadeFilenameRecommender
{
    private const GraphicsApiFamily DefaultGraphicsApiFamily = GraphicsApiFamily.Dxgi;

    internal static ReShadeFilenameRecommendation Recommend(ReShade? installedReShade,
        GraphicsApiFamily? detectedGraphicsApiFamily, WebLink? lookupLink)
    {
        if (installedReShade is not null)
            return new ReShadeFilenameRecommendation(GetInstalledOption(installedReShade),
                ReShadeTexts.GetInstalledHintText(installedReShade.SelectedFilename), null);

        var defaultOption = GetApiOption(DefaultGraphicsApiFamily);

        return detectedGraphicsApiFamily switch
        {
            null =>
                new ReShadeFilenameRecommendation(defaultOption,
                    ReShadeTexts.GetNotDetectedHintText(defaultOption.Label), lookupLink),
            GraphicsApiFamily.Dxgi or GraphicsApiFamily.D3D9 or GraphicsApiFamily.OpenGL =>
                GetDetectedRecommendation(detectedGraphicsApiFamily.Value),
            GraphicsApiFamily.D3D8 =>
                new ReShadeFilenameRecommendation(GetApiOption(GraphicsApiFamily.D3D9), ReShadeTexts.D3D8HintText,
                    null),
            GraphicsApiFamily.Vulkan =>
                new ReShadeFilenameRecommendation(defaultOption, ReShadeTexts.VulkanHintText, null),
            _ => throw new UnreachableException($"No ReShade filename recommendation for graphics API family " +
                                                $"\"{detectedGraphicsApiFamily}\"")
        };
    }

    private static ReShadeFilenameRecommendation GetDetectedRecommendation(GraphicsApiFamily detectedApiFamily)
    {
        var detectedOption = GetApiOption(detectedApiFamily);

        return new ReShadeFilenameRecommendation(detectedOption, ReShadeTexts.GetDetectedHintText(detectedOption.Label),
            null);
    }

    private static ReShadeFilenameOption GetInstalledOption(ReShade installedReShade)
    {
        var installedFilename = installedReShade.SelectedFilename;
        var listedOption = ReShadeFilenameOption.ApiOptions
            .Concat(ReShadeFilenameOption.AdvancedOptions)
            .FirstOrDefault(option => option.GetFilename(installedReShade.Arch) == installedFilename);

        return listedOption
               ?? new ReShadeFilenameOption(ReShadeTexts.InstalledFileLabel, installedFilename, installedFilename,
                   null);
    }

    private static ReShadeFilenameOption GetApiOption(GraphicsApiFamily apiFamily)
    {
        var proxyFilename = ReShade.GetProxyFilename(apiFamily);

        return ReShadeFilenameOption.ApiOptions.Single(option => option.Filename64Bit == proxyFilename);
    }
}
