// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.Scanners.Common.Enums;

internal enum SteamAppType : uint
{
    Game = 1,
    Application = 2,
    Tool = 4,
    Demo = 8,
    Dlc = 32
}
