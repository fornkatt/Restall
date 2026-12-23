// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Infrastructure.Scanners.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Infrastructure.DTOs.Scanners;

/// <summary>
/// App types and launch options steam has storing for an app
/// <br/>
/// Only "Game" is kept by the scanner, Launch options are only read for games
/// </summary>
internal sealed record SteamAppInfo(SteamAppType Type, Result<ImmutableArray<SteamLaunchOption>> LaunchOptions)
{
    public bool IsGame => Type == SteamAppType.Game;

    public ImmutableArray<SteamLaunchOption> UsableLaunchOptions =>
        LaunchOptions.IsSuccess ? LaunchOptions.Value : [];
}
