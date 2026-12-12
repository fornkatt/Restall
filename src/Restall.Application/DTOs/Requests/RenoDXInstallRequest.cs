// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;

namespace Restall.Application.DTOs.Requests;

public sealed record RenoDXInstallRequest(
    Game Game,
    RenoDX.Branch Branch,
    Architecture Architecture,
    string? NightlyVersion = null);
