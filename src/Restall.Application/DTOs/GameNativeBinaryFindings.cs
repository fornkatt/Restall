// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;

namespace Restall.Application.DTOs;

public sealed record GameNativeBinaryFindings(
    Architecture? DetectedArchitecture,
    GraphicsApiFamily? DetectedGraphicsApiFamily,
    bool MayUseD3D9);
