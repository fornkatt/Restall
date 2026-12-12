// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Domain.Common.Enums;

namespace Restall.Infrastructure.Services;

// Game Executable Reader Logging — EventId range: 2250 - 2299
internal sealed partial class GameExecutableReader
{
    [LoggerMessage(EventId = 2250, Level = LogLevel.Warning,
        Message = "Failed to read the game executables in \"{ExecutableDirectory}\"")]
    private partial void LogGameExecutablesReadFailure(string executableDirectory, Exception ex);

    [LoggerMessage(EventId = 2251, Level = LogLevel.Debug,
        Message = "Read the exe file \"{Filename}\" as architecture {Architecture}. Imports graphics library: " +
                  "{ImportsGraphicsLibrary}")]
    private partial void LogGameExecutableRead(string filename, Architecture architecture, bool importsGraphicsLibrary);
}
