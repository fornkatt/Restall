// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.DTOs.Scanners;

internal sealed record SteamLaunchOption(
    string Executable,
    string? WorkingDirectory,
    string? Type,
    string? OsList,
    bool OwnsDlc);

