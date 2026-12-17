// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Domain.Entities;

namespace Restall.Infrastructure.Scanners;

// Heroic Scanner Logging — EventId range: 2300 - 2349
internal sealed partial class HeroicScanner
{
    [LoggerMessage(EventId = 2300, Level = LogLevel.Error,
        Message = "Failed to read the {Platform} Heroic library file \"{LibraryPath}\"")]
    private partial void HeroicLibraryReadFailure(Game.Platform platform,
        string libraryPath, Exception ex);

    [LoggerMessage(EventId = 2301, Level = LogLevel.Error,
        Message = "Failed to read the {Platform} Heroic 'installed.json' file in \"{InstalledJsonPath}\"")]
    private partial void InstalledJsonReadFailure(Game.Platform platform,
        string installedJsonPath, Exception ex);

    [LoggerMessage(EventId = 2303, Level = LogLevel.Warning,
        Message = "Could not find the app name for {Platform} Heroic game at \"{InstallPath}\"")]
    private partial void AppNameNotFound(Game.Platform platform, string installPath);

    [LoggerMessage(EventId = 2304, Level = LogLevel.Warning,
        Message = "Could not find the install path for {Platform} Heroic game with app name: \"{AppName}\"")]
    private partial void InstallPathNotFound(Game.Platform platform,
        string? appName);

    [LoggerMessage(EventId = 2305, Level = LogLevel.Warning,
        Message =
            "Could not find the name for {Platform} Heroic game with \"{AppName}\" at: \"{InstallPath}\"")]
    private partial void GameNameNotFound(Game.Platform platform, string appName,
        string installPath);

    [LoggerMessage(EventId = 2306, Level = LogLevel.Warning,
        Message = "Could not find {Platform} Heroic library file \"{LibraryPath}\"" +
                  " — all {Platform} Heroic games will be skipped")]
    private partial void LibraryEmpty(Game.Platform platform,
        string libraryPath);

    [LoggerMessage(EventId = 2307, Level = LogLevel.Warning,
        Message =
            "Could not find library entry for {Platform} Heroic game \"{AppName}\" in \"{LibraryPath}\"")]
    private partial void LibraryEntryNotFound(Game.Platform platform,
        string? appName, string libraryPath);

    [LoggerMessage(EventId = 2308, Level = LogLevel.Debug,
        Message = "No entries found in {Platform} Heroic installed file \"{InstalledJsonPath}\"")]
    private partial void InstalledEmpty(Game.Platform platform,
        string installedJsonPath);
}
