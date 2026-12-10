// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Text.RegularExpressions;

namespace Restall.Application.Helpers;

public static partial class ArchitectureRecommender
{
    [GeneratedRegex(@"\b32[\s-]?bit\b", RegexOptions.IgnoreCase)]
    private static partial Regex ThirtyTwoBitRegex();

    public static Architecture Recommend(ReShade? installedReShade, RenoDX? installedRenoDX,
        Architecture? detectedArchitecture, RenoDXModMatch match) =>
        installedReShade?.Arch
        ?? installedRenoDX?.Arch
        ?? detectedArchitecture
        ?? RecommendFromRenoDXMatch(match)
        ?? Architecture.X64;

    private static Architecture? RecommendFromRenoDXMatch(RenoDXModMatch match) =>
        match.UnityGenericMod is { } unityGenericMod
            ? RecommendFromRenoDXUnityGenericMod(unityGenericMod)
            : GetArchitectureFromRenoDXBuild(match.GetAddonFilename(Architecture.X64),
                match.GetAddonFilename(Architecture.X32));

    private static Architecture? GetArchitectureFromRenoDXBuild(string? addonFilename, string? addonFilename32) =>
        (addonFilename, addonFilename32) switch
        {
            (not null, null) => Architecture.X64,
            (null, not null) => Architecture.X32,
            _ => null
        };

    private static Architecture? RecommendFromRenoDXUnityGenericMod(RenoDXUnityGenericMod unityGenericMod) =>
        Mentions32Bit(unityGenericMod.Comments)
            ? Architecture.X32
            : null;

    private static bool Mentions32Bit(string? text) =>
        text is not null && ThirtyTwoBitRegex().IsMatch(text);
}
