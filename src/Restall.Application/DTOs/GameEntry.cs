// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;

namespace Restall.Application.DTOs;

public sealed record GameEntry(
    Game Game,
    Architecture RecommendedArchitecture,
    string RecommendedArchitectureHintText,
    ReShadeFilenameRecommendation ReShadeFilenameRecommendation,
    RenoDXEntry RenoDXEntry,
    UpdateAvailability? ReShadeUpdate);
