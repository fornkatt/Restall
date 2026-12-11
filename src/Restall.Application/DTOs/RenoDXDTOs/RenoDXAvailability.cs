// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.Immutable;

namespace Restall.Application.DTOs.RenoDXDTOs;

public sealed record RenoDXAvailability(
    bool IsSupported,
    RenoDXDownloadOptions? DownloadOptions,
    RenoDXModLink? ManualSource,
    ImmutableArray<RenoDXAvailability.Notice> Notices,
    RenoDXGenericAddonInfo? GenericAddonInfo,
    bool CanPickArchitecture)
{
    public static readonly RenoDXAvailability NotSupported = new(false, null, null, [], null, false);

    public enum Notice
    {
        EngineFallback,
        GameSpecificModAvailable,
        NoBuildForArchitecture,
        InstalledArchitectureMismatch,
        NoDownloadListed,
        SnapshotFileUnconfirmed,
        AmbiguousMatch,
        ReShadeNotFoundInGameFolder
    }
}
