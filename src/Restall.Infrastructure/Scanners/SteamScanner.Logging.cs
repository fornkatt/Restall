// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Infrastructure.Scanners.Common.Enums;

namespace Restall.Infrastructure.Scanners;

// Steam Scanner Logging — EventId range: 1750 - 1799
internal sealed partial class SteamScanner
{
    [LoggerMessage(EventId = 1750, Level = LogLevel.Error,
        Message = "Failed to read acf file \"{Acf}\" in the Steam library")]
    private partial void LogSteamAcfFileReadFailure(string acf, Exception ex);

    [LoggerMessage(EventId = 1751, Level = LogLevel.Debug,
        Message = "Could not find 'steamapps' in Steam library folder: \"{LibraryFolder}\"")]
    private partial void LogSteamAppsFolderNotFound(string libraryFolder);

    [LoggerMessage(EventId = 1752, Level = LogLevel.Debug,
        Message = "Could not find name of Steam game with AppId: \"{AppId}\" in acf: \"{Acf}\" in appmanifest")]
    private partial void LogSteamGameNameNotFound(string appId, string acf);

    [LoggerMessage(EventId = 1753, Level = LogLevel.Debug,
        Message = "Could not find the install directory for Steam game \"{Name}\" with AppId: \"{AppId}\"")]
    private partial void LogSteamInstallDirectoryNotFound(string name, string appId);

    [LoggerMessage(EventId = 1754, Level = LogLevel.Debug,
        Message = "Could not find the root path \"{RootPath}\" for Steam game \"{Name}\" with AppId: \"{AppId}\"")]
    private partial void LogSteamRootPathNotFound(string rootPath, string name, string appId);

    [LoggerMessage(EventId = 1755, Level = LogLevel.Error,
        Message = "Failed to scan the Steam library \"{Library}\"")]
    private partial void LogSteamLibraryScanFailure(string library, Exception ex);

    [LoggerMessage(EventId = 1756, Level = LogLevel.Debug,
        Message = "Ignoring \"{Name}\" with AppId: \"{AppId}\" — Steam app type {Type} is not a game")]
    private partial void LogSteamAppNotAGame(string name, string appId, SteamAppType type);

}
