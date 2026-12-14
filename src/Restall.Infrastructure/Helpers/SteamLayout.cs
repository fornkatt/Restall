// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Interfaces;

namespace Restall.Infrastructure.Helpers;

/// <summary>
/// Steam's registry and folder layout, shared by SteamScanner and GameCoverService
/// so both find the Steam root the same way.
/// Combine the Linux candidates with HostFolders to get full paths.
/// </summary>
/// <remarks>
///     <para>
/// Windows: read SteamPath from 'HKCU' first,
/// then fall back to InstallPath in 'HKLM'.
///     </para>
///     <para>
/// The 'HKLM' key must name WOW6432Node. Steam's installer is 32-bit, so on 64-bit Windows its key is redirected
/// there. Restall is 64-bit and isn't redirected, so SOFTWARE\Valve\Steam would not find it.
///     </para>
///     <para>
/// Linux: check the candidates in the order listed here; first Found, else first AccessDenied, else the first candidate.
///     </para>
/// </remarks>
internal static class SteamLayout
{
    private const string CurrentUserKeyPath = @"Software\Valve\Steam";
    private const string SteamPathValueName = "SteamPath";
    private const string LocalMachineKeyPath = @"SOFTWARE\WOW6432Node\Valve\Steam";
    private const string InstallPathValueName = "InstallPath";
    private const string DotSteamPath = ".steam/steam";
    private const string SnapPath = "snap/steam/common/.local/share/Steam";
    private const string DataHomeFolderName = "Steam";

    internal static string FindRoot(HostFolders hostFolders, IRegistryReader registryReader)
    {
        var registryPath =
            GameScanHelper.GetStringValue(registryReader.ReadCurrentUserKey(CurrentUserKeyPath),
                SteamLayout.SteamPathValueName)
            ?? GameScanHelper.GetStringValue(registryReader.ReadLocalMachineKey(LocalMachineKeyPath),
                SteamLayout.InstallPathValueName);

        if (GameScanHelper.NormalizePath(registryPath) is { } steamPath)
            return steamPath;
        SourceAvailability[] candidates =
        [
            GameScanHelper.GetPathAvailability(
                GameScanHelper.NormalizePath(Path.Combine(hostFolders.UserProfile, DotSteamPath))!),
            GameScanHelper.GetPathAvailability(
                GameScanHelper.NormalizePath(Path.Combine(hostFolders.DataHome, DataHomeFolderName))!),
            GameScanHelper.GetPathAvailability(
                GameScanHelper.NormalizePath(Path.Combine(hostFolders.UserProfile, SnapPath))!)
        ];
        var picked = candidates.FirstOrDefault(c => c.Presence is SourcePresence.Found)
                     ?? candidates.FirstOrDefault(c => c.Presence is SourcePresence.AccessDenied)
                     ?? candidates[0];
        return picked.ProbedPath!;
    }

}
