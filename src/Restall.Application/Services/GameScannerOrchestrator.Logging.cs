// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Application.Services;

// Game Scanner Orchestrator Logging — EventId range: 1550 - 1599
public sealed partial class GameScannerOrchestrator
{
    [LoggerMessage(EventId = 1550, Level = LogLevel.Information,
        Message = "Scanning \"{SourceName}\"")]
    private partial void LogSourceScanStarted(string sourceName);

    [LoggerMessage(EventId = 1551, Level = LogLevel.Information,
        Message = "Finished scanning \"{SourceName}\" — found {GameCount} games")]
    private partial void LogSourceScanFinished(string sourceName, int gameCount);

}
