// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.GameScanDTOs;

namespace Restall.Application.Tests.Fakes;

public class FakeGameScanProgress : IProgress<GameScanProgressReport>
{
    public List<GameScanProgressReport> Reports { get; } = [];

    public void Report(GameScanProgressReport value) =>
        Reports.Add(value);
}
