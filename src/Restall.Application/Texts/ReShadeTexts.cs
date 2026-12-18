// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Entities;

namespace Restall.Application.Texts;

internal static class ReShadeTexts
{
    internal const string DirectX10To12Label = "DirectX 10/11/12";
    internal const string DirectX9Label = "DirectX 9";
    internal const string OpenGLLabel = "OpenGL";
    internal const string DirectX12OnlyLabel = "DirectX 12 only";
    internal const string DirectX11OnlyLabel = "DirectX 11 only";
    internal const string DirectX10OnlyLabel = "DirectX 10 only";
    internal const string ExternalLoaderLabel = "External loader";
    internal const string AsiLoaderLabel = "ASI loader";
    internal const string InstalledFileLabel = "Installed file";

    internal const string OpenGLLinuxNoticeText =
        "You might need to add WINEDLLOVERRIDES=\"opengl32=n,b\" to the launch options " +
        "(add \"%command%\" to the end for Steam), or ReShade may not load.";

    internal const string VulkanHintText =
        "Vulkan detected. Restall cannot install ReShade for Vulkan yet so none of these options may work.";

    internal const string D3D8HintText =
        "DirectX 8 detected. ReShade needs a DirectX 8 to 9 wrapper in the game folder, " +
        $"which allows ReShade to load under DirectX 9 as {ReShade.D3D9Filename}.";

    internal static string GetNotDetectedHintText(string defaultApiLabel) =>
        $"Graphics API not detected, the default is {defaultApiLabel}. " +
        "Look up which one this game uses on PCGW if unsure.";

    internal static string GetMayUseD3D9HintText(string defaultApiLabel) =>
        $"Graphics API not detected, the default is {defaultApiLabel}, but this game may use {DirectX9Label}. " +
        "Look up which one it uses on PCGW if unsure.";

    internal static string GetInstalledHintText(string installedFilename) =>
        $"ReShade is currently installed as {installedFilename}, which is why it's pre-selected.";

    internal static string GetDetectedHintText(string detectedApiLabel) =>
        $"{detectedApiLabel} detected for this game.";
}
