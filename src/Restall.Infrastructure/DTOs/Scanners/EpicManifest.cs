// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.DTOs.Scanners;

internal sealed record EpicManifest(
    string DisplayName,
    string InstallLocation,
    string AppName);
