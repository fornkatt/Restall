// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Application.Common.Enums;

public enum ErrorType
{
    None,

    // File extraction
    ToolNotFound,
    ExtractionFailed,
    ProcessStartFailed,

    // Filesystem
    PermissionDenied,
    FileSystemError,
    DirectoryNotFound,

    //Network
    DownloadFailed,
    NetworkTimeout,
    PageLoadFailure,

    // Install
    FileNotFound,

    // RenoDX mod source
    RenoDXModDatabaseUnavailable,

    //JSON
    JsonParseFailure,
    JsonArrayNotFound,

    // Registry
    RegistryReadFailure,

    // XML
    XmlParseFailure,

    // VDF
    VdfParseFailure

}
