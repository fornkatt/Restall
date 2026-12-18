// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Domain.Common.Enums;

namespace Restall.Infrastructure.Services;

// Game Native Binary Reader Logging — EventId range: 2250 - 2299
internal sealed partial class GameNativeBinaryReader
{
    [LoggerMessage(EventId = 2250, Level = LogLevel.Warning,
        Message = "Failed to read the game executables in \"{ExecutableDirectory}\"")]
    private partial void LogGameExecutablesReadFailure(string executableDirectory, Exception ex);

    /// <summary>
    /// Must be guarded at the call site with ILogger.IsEnabled(LogLevel.Debug)
    /// </summary>
    [LoggerMessage(EventId = 2251, Level = LogLevel.Debug, SkipEnabledCheck = true,
        Message = "Read the exe file \"{Filename}\" as architecture {Architecture}. Imported graphics libraries: " +
                  "\"{ImportedGraphicsLibraries}\"")]
    private partial void LogGameExecutableRead(string filename, Architecture architecture,
        string importedGraphicsLibraries);

    [LoggerMessage(EventId = 2252, Level = LogLevel.Warning,
        Message = "Failed to read the graphics library names in the file \"{FilePath}\"")]
    private partial void LogGraphicsLibraryNamesReadFailure(string filePath, Exception ex);

    /// <summary>
    /// Must be guarded at the call site with ILogger.IsEnabled(LogLevel.Debug)
    /// </summary>
    [LoggerMessage(EventId = 2253, Level = LogLevel.Debug, SkipEnabledCheck = true,
        Message = "Searched the whole file \"{Filename}\" for graphics library names. Found: " +
                  "\"{NamedGraphicsLibraries}\"")]
    private partial void LogGraphicsLibrariesNamedInFile(string filename, string namedGraphicsLibraries);

    [LoggerMessage(EventId = 2254, Level = LogLevel.Warning,
        Message = "Failed to read the game DLLs in \"{ExecutableDirectory}\"")]
    private partial void LogGameDllsReadFailure(string executableDirectory, Exception ex);

    /// <summary>
    /// Must be guarded at the call site with ILogger.IsEnabled(LogLevel.Debug)
    /// </summary>
    [LoggerMessage(EventId = 2255, Level = LogLevel.Debug, SkipEnabledCheck = true,
        Message = "Read the DLL file \"{Filename}\" as architecture {Architecture}. Imported graphics libraries: " +
                  "\"{ImportedGraphicsLibraries}\"")]
    private partial void LogGameDllRead(string filename, Architecture architecture, string importedGraphicsLibraries);
}
