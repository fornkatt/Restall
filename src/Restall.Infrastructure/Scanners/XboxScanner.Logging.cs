// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Scanners;

// Xbox Scanner Logging — EventId range: 1850 - 1899
internal sealed partial class XboxScanner
{
    [LoggerMessage(EventId = 1850, Level = LogLevel.Error,
        Message = "Failed to find the real game folder behind \"{PackageRoot}\"")]
    private partial void LogXboxGameFolderResolveFailure(string packageRoot, Exception ex);

    [LoggerMessage(EventId = 1851, Level = LogLevel.Warning,
        Message = "Could not find game name in \"{GameDirectory}\"")]
    private partial void LogXboxGameNameNotFound(string gameDirectory);

    [LoggerMessage(EventId = 1852, Level = LogLevel.Warning,
        Message = "Could not find the 'Microsoft Game Config' for Xbox game \"{SubDir}\" in \"{ConfigPath}\"")]
    private partial void LogXboxGameConfigNotFound(string subDir, string configPath);

    [LoggerMessage(EventId = 1853, Level = LogLevel.Error,
        Message = "Failed to read the Xbox game config \"{ConfigPath}\"")]
    private partial void LogXboxGameConfigReadFailure(string configPath, Exception ex);

    [LoggerMessage(EventId = 1854, Level = LogLevel.Error,
        Message = "Failed to parse the Xbox game config \"{ConfigPath}\"")]
    private partial void LogXboxGameConfigParseFailure(string configPath, Exception ex);

}
