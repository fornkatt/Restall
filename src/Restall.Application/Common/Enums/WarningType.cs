// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Application.Common.Enums;

public enum WarningType
{
    None,

    // RenoDX
    RenoDXModDatabaseIncomplete,
    RenoDXNightliesIncomplete,
    RenoDXSnapshotFileListUnavailable,

    //Game Scan
    GameScanEntriesSkipped
}
