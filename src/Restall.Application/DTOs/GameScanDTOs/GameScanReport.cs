// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Collections.Immutable;

namespace Restall.Application.DTOs.GameScanDTOs;

public sealed record GameScanReport(
    ImmutableArray<ScannedGame> Games,
    ImmutableArray<DeniedGameSource> DeniedSources,
    ImmutableArray<FailedGameSource> FailedSources,
    ImmutableArray<IncompleteGameSource> IncompleteSources);
