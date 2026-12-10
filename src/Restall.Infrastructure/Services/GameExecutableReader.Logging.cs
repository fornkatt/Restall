// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Services;

// Game Executable Reader Logging — EventId range: 2200 - 2249
internal sealed partial class GameExecutableReader
{
    [LoggerMessage(EventId = 2200, Level = LogLevel.Warning,
        Message = "Failed to read the game executables in \"{ExecutableDirectory}\"")]
    private partial void LogGameExecutablesReadFailure(string executableDirectory, Exception ex);
}
