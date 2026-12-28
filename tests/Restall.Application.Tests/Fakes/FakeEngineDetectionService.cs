// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;

namespace Restall.Application.Tests.Fakes;

public class FakeEngineDetectionService : IEngineDetectionService
{
    private bool _returnNoExecutable;
    public void ReturnNoExecutable() => _returnNoExecutable = true;

    public Result<GameExecutableInfo> Inspect(ScannedGame scannedGame) =>
        _returnNoExecutable
            ? Result<GameExecutableInfo>.Error("No game executable found", ErrorType.FileNotFound)
            : Result<GameExecutableInfo>.Success(new GameExecutableInfo(
                Path.Combine(scannedGame.InstallFolder, "TestGame.exe"), Game.Engine.Unknown));

}
