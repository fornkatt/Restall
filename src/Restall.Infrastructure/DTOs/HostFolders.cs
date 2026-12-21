// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.DTOs;

internal sealed record HostFolders(
    string UserProfile,
    string ProgramData,
    string RoamingAppData)
{
    private const string ConfigFolderName = ".config";
    private const string LocalFolderName = ".local";
    private const string ShareFolderName = "share";
    public string ConfigHome { get; } = Path.Combine(UserProfile, ConfigFolderName);
    public string DataHome { get; } = Path.Combine(UserProfile, LocalFolderName, ShareFolderName);
}

