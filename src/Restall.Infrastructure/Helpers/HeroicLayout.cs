// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;

namespace Restall.Infrastructure.Helpers;

internal static class HeroicLayout
{
    private const string FolderName = "heroic";
    private const string StoreCacheFolderName = "store_cache";
    private const string EpicLibraryFileName = "legendary_library.json";
    private const string GOGLibraryFileName = "gog_library.json";
    private const string FlatpakPath = ".var/app/com.heroicgameslauncher.hgl/config/heroic";

    internal static string FindRoot(HostFolders hostFolders) =>
        GameScanHelper.PickCandidatePath(
            Path.Combine(hostFolders.RoamingAppData, FolderName),
            Path.Combine(hostFolders.ConfigHome, FolderName),
            GameScanHelper.NormalizePath(Path.Combine(hostFolders.UserProfile, FlatpakPath))!);

    internal static string GetLibraryPath(string heroicRoot, Game.Platform platform) =>
        Path.Combine(heroicRoot, StoreCacheFolderName, platform switch
        {
            Game.Platform.Epic => EpicLibraryFileName,
            Game.Platform.GOG => GOGLibraryFileName,
            _ => throw new ArgumentOutOfRangeException(nameof(platform), "Unsupported Platform")
        });
}
