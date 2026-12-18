// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Scanners;

// EA Scanner Logging — EventId range: 1600 - 1649
internal sealed partial class EAScanner
{
    [LoggerMessage(EventId = 1600, Level = LogLevel.Error,
        Message = "Failed to scan EA library: \"{SubKey}\"")]
    private partial void LogEAScanFailure(string subKey, Exception ex);

    [LoggerMessage(EventId = 1601, Level = LogLevel.Debug,
        Message = "Could not find install path for the game \"{SubKey}\" in \"{KeyPath}\"")]
    private partial void LogEAInstallPathNotFound(string subKey, string keyPath);

    [LoggerMessage(EventId = 1602, Level = LogLevel.Warning,
        Message = "Display name for \"{SubName}\" in EA Scanner is empty")]
    private partial void LogEAGameDisplayNameEmpty(string subName);
}
