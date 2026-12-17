// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Scanners;

// GOG Scanner Logging — EventId range: 1700 - 1749
internal sealed partial class GOGScanner
{
    [LoggerMessage(EventId = 1700, Level = LogLevel.Warning,
        Message = "Could not find the install path for GOG game \"{Name}\" in \"{SubKey}\"")]
    private partial void LogGOGInstallPathNotFound(string name, string subKey);

    [LoggerMessage(EventId = 1701, Level = LogLevel.Warning,
        Message = "Display name for \"{SubName}\" in GOG Scanner is empty")]
    private partial void LogGOGGameDisplayNameEmpty(string subName);
}
