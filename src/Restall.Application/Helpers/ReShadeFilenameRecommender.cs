// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Diagnostics;

namespace Restall.Application.Helpers;

internal static class ReShadeFilenameRecommender
{
    private const GraphicsApiFamily DefaultGraphicsApiFamily = GraphicsApiFamily.Dxgi;

    private const string InstalledFileLabel = "Installed file";

    private const string VulkanHintText = "Vulkan detected. Restall cannot install ReShade for Vulkan yet " +
                                          "so none of these options may work.";

    private const string D3D8HintText = "DirectX 8 detected. ReShade needs a DirectX 8 to 9 wrapper in the game " +
                                        "folder, which allows ReShade to load under DirectX 9 as " +
                                        $"{ReShade.D3D9Filename}.";

    internal static ReShadeFilenameRecommendation Recommend(ReShade? installedReShade,
        GraphicsApiFamily? detectedGraphicsApiFamily, WebLink? lookupLink)
    {
        if (installedReShade is not null)
            return new ReShadeFilenameRecommendation(GetInstalledOption(installedReShade),
                GetInstalledHintText(installedReShade.SelectedFilename), null);

        var defaultOption = GetApiOption(DefaultGraphicsApiFamily);

        return detectedGraphicsApiFamily switch
        {
            null => new ReShadeFilenameRecommendation(defaultOption, GetNotDetectedHintText(defaultOption), lookupLink),
            GraphicsApiFamily.Dxgi or GraphicsApiFamily.D3D9 or GraphicsApiFamily.OpenGL =>
                GetDetectedRecommendation(detectedGraphicsApiFamily.Value),
            GraphicsApiFamily.D3D8 => new ReShadeFilenameRecommendation(GetApiOption(GraphicsApiFamily.D3D9),
                D3D8HintText, null),
            GraphicsApiFamily.Vulkan => new ReShadeFilenameRecommendation(defaultOption, VulkanHintText, null),
            _ => throw new UnreachableException($"No ReShade filename recommendation for graphics API family " +
                                                $"\"{detectedGraphicsApiFamily}\"")
        };
    }

    private static ReShadeFilenameRecommendation GetDetectedRecommendation(GraphicsApiFamily detectedApiFamily)
    {
        var detectedOption = GetApiOption(detectedApiFamily);

        return new ReShadeFilenameRecommendation(detectedOption, GetDetectedHintText(detectedOption), null);
    }

    private static ReShadeFilenameOption GetInstalledOption(ReShade installedReShade)
    {
        var installedFilename = installedReShade.SelectedFilename;
        var listedOption = ReShadeFilenameOption.ApiOptions
            .Concat(ReShadeFilenameOption.AdvancedOptions)
            .FirstOrDefault(option => option.GetFilename(installedReShade.Arch) == installedFilename);

        return listedOption
               ?? new ReShadeFilenameOption(InstalledFileLabel, installedFilename, installedFilename, null);
    }

    private static ReShadeFilenameOption GetApiOption(GraphicsApiFamily apiFamily)
    {
        var proxyFilename = ReShade.GetProxyFilename(apiFamily);

        return ReShadeFilenameOption.ApiOptions.Single(option => option.Filename64Bit == proxyFilename);
    }

    private static string GetNotDetectedHintText(ReShadeFilenameOption defaultOption) =>
        $"Graphics API not detected, the default is {defaultOption.Label}. " +
        $"Look up which one this game uses on PCGW if unsure.";

    private static string GetInstalledHintText(string installedFilename) =>
        $"ReShade is currently installed as {installedFilename}, which is why it's pre-selected.";

    private static string GetDetectedHintText(ReShadeFilenameOption detectedOption) =>
        $"{detectedOption.Label} detected for this game.";
}
