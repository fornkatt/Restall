// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;

namespace Restall.Application.DTOs.GameScanDTOs;

public sealed record FailedGameSource(
    GameSource Source,
    ErrorType ErrorType,
    string? Message,
    Exception? Exception);
