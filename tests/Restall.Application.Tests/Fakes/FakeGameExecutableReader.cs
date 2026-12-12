// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs;
using Restall.Application.Interfaces.Driven;
using System.Collections.Immutable;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeGameExecutableReader : IGameExecutableReader
{
    private ImmutableArray<GameExecutable> _gameExecutables = [];

    public void ReturnGameExecutables(params GameExecutable[] gameExecutables) =>
        _gameExecutables = [.. gameExecutables];

    public Result<ImmutableArray<GameExecutable>> ReadGameExecutables(string executableDirectory) =>
        Result<ImmutableArray<GameExecutable>>.Success(_gameExecutables);
}
