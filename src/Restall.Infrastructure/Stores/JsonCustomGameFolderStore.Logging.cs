// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Restall.Infrastructure.Stores;

// Custom Game Folder Store Logging — EventId range: 2350 - 2399
internal sealed partial class JsonCustomGameFolderStore
{
    [LoggerMessage(EventId = 2350, Level = LogLevel.Information,
        Message = "Copied custom game folders file from \"{LegacyFilePath}\" to \"{FilePath}\"")]
    private partial void LogLegacyFileCopyComplete(string legacyFilePath, string filePath);

    [LoggerMessage(EventId = 2351, Level = LogLevel.Warning,
        Message = "Failed to copy custom game folders file from \"{LegacyFilePath}\" to \"{FilePath}\"")]
    private partial void LogLegacyFileCopyFailure(string legacyFilePath, string filePath, Exception ex);
}
