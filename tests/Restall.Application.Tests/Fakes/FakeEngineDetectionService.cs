// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;

namespace Restall.Application.Tests.Fakes;

public class FakeEngineDetectionService : IEngineDetectionService
{
    private bool _returnNoExecutable;
    public void ReturnNoExecutable() => _returnNoExecutable = true;

    public Game? Inspect(ScannedGame scannedGame) =>
        _returnNoExecutable
            ? null
            : new Game
            {
                Name = scannedGame.Name,
                InstallFolder = scannedGame.InstallFolder,
                ExecutablePath = Path.Combine(scannedGame.InstallFolder, "TestGame.exe"),
                PlatformName = scannedGame.Platform,
                PlatformId = scannedGame.PlatformId
            };
}
