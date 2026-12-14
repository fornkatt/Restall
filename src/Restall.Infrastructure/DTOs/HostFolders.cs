// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.DTOs;

internal sealed record HostFolders(
    string UserProfile,
    string ConfigHome,
    string DataHome,
    string ProgramData,
    string RoamingAppData)
{
    internal static HostFolders FromEnvironment()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new HostFolders(
            userProfile,
            Path.Combine(userProfile, ".config"),
            Path.Combine(userProfile, ".local", "share"),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    }


}
