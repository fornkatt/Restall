// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Common;
using System.Collections.Immutable;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeGameExecutableReader : IGameExecutableReader
{
    private ImmutableArray<GameExecutable> _gameExecutables = [];
    private ImmutableArray<GameDll> _gameDlls = [];

    private Result<ImmutableArray<GraphicsLibrary>> _graphicsLibrariesNamedInFile =
        Result<ImmutableArray<GraphicsLibrary>>.Success([]);

    public void ReturnGameExecutables(params GameExecutable[] gameExecutables) =>
        _gameExecutables = [.. gameExecutables];

    public void ReturnGameDlls(params GameDll[] gameDlls) =>
        _gameDlls = [.. gameDlls];

    public void ReturnGraphicsLibrariesNamedInFile(params GraphicsLibrary[] graphicsLibraries) =>
        _graphicsLibrariesNamedInFile = Result<ImmutableArray<GraphicsLibrary>>.Success([.. graphicsLibraries]);

    public void ReturnGraphicsLibrariesNamedInFileFailure() =>
        _graphicsLibrariesNamedInFile =
            Result<ImmutableArray<GraphicsLibrary>>.Error(errorType: ErrorType.FileSystemError);

    public Result<ImmutableArray<GameExecutable>> ReadGameExecutables(string executableDirectory) =>
        Result<ImmutableArray<GameExecutable>>.Success(_gameExecutables);

    public Result<ImmutableArray<GameDll>> ReadGameDlls(string executableDirectory) =>
        Result<ImmutableArray<GameDll>>.Success(_gameDlls);

    public Result<ImmutableArray<GraphicsLibrary>> ReadGraphicsLibrariesNamedInFile(string executableDirectory,
        string filename) => _graphicsLibrariesNamedInFile;
}
