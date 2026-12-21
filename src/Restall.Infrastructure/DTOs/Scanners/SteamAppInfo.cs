// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.Scanners.Common.Enums;

namespace Restall.Infrastructure.DTOs.Scanners;
/// <summary>
/// App types steam is storing for its app
/// <br/>
/// Only "Game" is kept by the scanner, the other types are named for readability, i.e. in logs.
/// </summary>
internal sealed record SteamAppInfo(SteamAppType Type)
{
    public bool IsGame => Type == SteamAppType.Game;
}
