// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Common;
using System.Collections.Immutable;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeGameNativeBinaryReader : IGameNativeBinaryReader
{
    private ImmutableArray<GameExecutable>? _gameExecutables = [];
    private ImmutableArray<GameDll>? _gameDlls = [];
    private ImmutableArray<GraphicsLibrary>? _graphicsLibrariesNamedInFile = [];

    public void ReturnGameExecutables(params GameExecutable[] gameExecutables) =>
        _gameExecutables = [.. gameExecutables];

    public void ReturnGameExecutablesFailure() =>
        _gameExecutables = null;

    public void ReturnGameDlls(params GameDll[] gameDlls) =>
        _gameDlls = [.. gameDlls];

    public void ReturnGraphicsLibrariesNamedInFile(params GraphicsLibrary[] graphicsLibraries) =>
        _graphicsLibrariesNamedInFile = [.. graphicsLibraries];

    public void ReturnGraphicsLibrariesNamedInFileFailure() =>
        _graphicsLibrariesNamedInFile = null;

    public ImmutableArray<GameExecutable>? ReadGameExecutables(string executableDirectory) => _gameExecutables;

    public ImmutableArray<GameDll>? ReadGameDlls(string executableDirectory) => _gameDlls;

    public ImmutableArray<GraphicsLibrary>? ReadGraphicsLibrariesNamedInFile(string executableDirectory,
        string filename) => _graphicsLibrariesNamedInFile;
}
