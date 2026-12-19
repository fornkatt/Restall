// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;

namespace Restall.Infrastructure.Services;

internal sealed class PathService : IPathService
{
    private static readonly string s_userProfileDirectory =
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private static readonly string s_commonAppDataDirectory =
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

    public IReadOnlyList<string> GetSteamLinuxPaths() =>
    [
        Path.Combine(s_userProfileDirectory, ".steam", "steam"),
        Path.Combine(s_userProfileDirectory, ".local", "share", "Steam"),
        Path.Combine(s_userProfileDirectory, "snap", "steam", "common", ".local", "share", "Steam")
    ];

    public string GetEpicInstallPath() =>
        Path.Combine(s_commonAppDataDirectory, "Epic", "EpicGamesLauncher", "Data", "Manifests");

    public string GetHeroicPath() => OperatingSystem.IsWindows()
        ? Path.Combine(s_userProfileDirectory, "AppData", "Roaming", "heroic")
        : Path.Combine(s_userProfileDirectory, ".config", "heroic");

    public string GetHeroicInstalledPath(Game.Platform platform) => platform switch
    {
        Game.Platform.Epic => Path.Combine(GetHeroicPath(), "legendaryConfig", "legendary", "installed.json"),
        Game.Platform.GOG => Path.Combine(GetHeroicPath(), "gog_store", "installed.json"),
        _ => throw new ArgumentOutOfRangeException(nameof(platform), "Unsupported Platform")
    };

    public string GetHeroicStoreCache(Game.Platform platform, string destination) => platform switch
    {
        Game.Platform.Epic => Path.Combine(GetHeroicPath(), "store_cache", destination),
        Game.Platform.GOG => Path.Combine(GetHeroicPath(), "store_cache", destination),
        _ => throw new ArgumentOutOfRangeException(nameof(platform), "Unsupported Platform")
    };
}
