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

    private readonly string _reShadeCacheBaseDir;
    private readonly string _reShadeDownloadCacheBaseDir;
    private readonly string _renoDXDownloadCacheBaseDir;

    public PathService(string cacheDirectory, string downloadCacheDirectory)
    {
        _reShadeCacheBaseDir = Path.Combine(cacheDirectory, "ReShade");
        _reShadeDownloadCacheBaseDir = Path.Combine(downloadCacheDirectory, "ReShade");
        _renoDXDownloadCacheBaseDir = Path.Combine(downloadCacheDirectory, "RenoDX");
    }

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



    public string GetReShadeCachePath(ReShade reShade) =>
        Path.Combine(_reShadeCacheBaseDir, reShade.BranchName.ToString(), reShade.Version!);

    public string GetRenoDXSnapshotDownloadPath(string snapshotVersion, string addonFilename) =>
        Path.Combine(_renoDXDownloadCacheBaseDir, nameof(RenoDX.Branch.Snapshot), snapshotVersion, addonFilename);

    public string GetRenoDXNightlyDownloadPath(string nightlyVersion, string addonFilename) =>
        Path.Combine(_renoDXDownloadCacheBaseDir, nameof(RenoDX.Branch.Nightly), nightlyVersion, addonFilename);

    public string GetRenoDXDirectDownloadPath(string addonFilename) =>
        Path.Combine(_renoDXDownloadCacheBaseDir, nameof(RenoDX.Branch.Direct), addonFilename);

    public string GetReShadeDownloadCacheDirectory(ReShade.Branch branch) =>
        Path.Combine(_reShadeDownloadCacheBaseDir, branch.ToString());

    public string GetReShadeInstallerFilePath(ReShade.Branch branch, string version) =>
        Path.Combine(GetReShadeDownloadCacheDirectory(branch), $"ReShade_Setup_{version}_Addon.exe");

    public string GetReShadeExtractedFilePath(ReShade reShade) =>
        Path.Combine(GetReShadeCachePath(reShade), reShade.OriginalFileName);
}
