// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Domain.Entities;
using System.Collections.Immutable;

namespace Restall.Application.Interfaces.Driven;

public interface IGameScanner
{
    GameSource Source { get; }
    SourceAvailability CheckAvailability();
    Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default);
}
