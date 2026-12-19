// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Scanners;

// Epic Scanner Logging — EventId range: 1650 - 1699
internal sealed partial class EpicScanner
{
    [LoggerMessage(EventId = 1650, Level = LogLevel.Error,
        Message = "Failed to read the Epic Games manifest \"{File}\"")]
    private partial void LogEpicManifestReadFailure(string file, Exception ex);

    [LoggerMessage(EventId = 1651, Level = LogLevel.Warning,
        Message = "Could not find the game name in the Epic Games manifest \"{File}\"")]
    private partial void LogEpicGameNameNotFound(string file);

    [LoggerMessage(EventId = 1652, Level = LogLevel.Warning,
        Message = "Could not find the install folder \"{InstallPath}\" for Epic game \"{Name}\" with item: \"{Item}\"")]
    private partial void LogEpicGameInstallFolderNotFound(string installPath, string name, string item);

    [LoggerMessage(EventId = 1653, Level = LogLevel.Warning,
        Message = "Could not find the install path for Epic game \"{Name}\" with item: \"{Item}\"")]
    private partial void LogEpicGameInstallPathNotFound(string name, string item);

    [LoggerMessage(EventId = 1654, Level = LogLevel.Error,
        Message = "Failed to parse the Epic Games manifest \"{File}\"")]
    private partial void LogEpicManifestParseFailure(string file, Exception ex);
}
