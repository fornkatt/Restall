// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.GameScanDTOs;


namespace Restall.Application.Interfaces.Driven;

public interface IEngineDetectionService
{
    Result<GameExecutableInfo> Inspect(ScannedGame scannedGame);
}
