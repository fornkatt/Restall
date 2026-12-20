// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Services;

// RenoDX Mod Source Fetch Logging — EventId range: 1950 - 1999
internal sealed partial class RenoDXModSourceService
{
    [LoggerMessage(EventId = 1950, Level = LogLevel.Information,
        Message = "Fetching RenoDX mod source file \"{Url}\"")]
    private partial void LogRenoDXDatabaseFileFetchStart(string url);

    [LoggerMessage(EventId = 1951, Level = LogLevel.Information,
        Message = "Read {EntryCount} RenoDX mod entries from \"{Url}\" — skipped count: {SkippedCount}")]
    private partial void LogRenoDXDatabaseFileReadComplete(int entryCount, string url, int skippedCount);

    [LoggerMessage(EventId = 1952, Level = LogLevel.Warning,
        Message = "Failed to read RenoDX mod entry in \"{Url}\"\n" +
                  "Raw entry: {RawEntry}")]
    private partial void LogRenoDXDatabaseFileEntryReadFailure(string url, string rawEntry,
        Exception ex);

    [LoggerMessage(EventId = 1953, Level = LogLevel.Warning,
        Message = "Could not find 'RenoDX' mod entry in \"{Url}\" — found 'null', entry skipped")]
    private partial void LogRenoDXDatabaseFileEntryNotFound(string url);

    [LoggerMessage(EventId = 1954, Level = LogLevel.Warning,
        Message = "Failed to download RenoDX mod source file \"{Url}\"")]
    private partial void LogRenoDXDatabaseFileDownloadFailure(string url, Exception ex);

    [LoggerMessage(EventId = 1955, Level = LogLevel.Warning,
        Message = "Failed to download RenoDX mod source file \"{Url}\" — the request timed out")]
    private partial void LogRenoDXDatabaseFileRequestTimeout(string url, Exception ex);

    [LoggerMessage(EventId = 1956, Level = LogLevel.Warning,
        Message = "Failed to parse RenoDX mod source file \"{Url}\" as a JSON array")]
    private partial void LogRenoDXDatabaseFileParseFailure(string url, Exception ex);

    [LoggerMessage(EventId = 1957, Level = LogLevel.Warning,
        Message = "Could not find a JSON array in RenoDX mod source file \"{Url}\" — found 'null'")]
    private partial void LogRenoDXDatabaseFileArrayNotFound(string url);
}
