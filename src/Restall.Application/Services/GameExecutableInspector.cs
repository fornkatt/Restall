// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using System.Collections.Immutable;

namespace Restall.Application.Services;

public sealed class GameExecutableInspector
{
    private readonly IGameExecutableReader _gameExecutableReader;

    public GameExecutableInspector(
        IGameExecutableReader gameExecutableReader)
    {
        _gameExecutableReader = gameExecutableReader;
    }

    public GameExecutableFindings Inspect(string executableDirectory)
    {
        var nonFilteredGameExecutables = _gameExecutableReader.ReadGameExecutables(executableDirectory);

        if (!nonFilteredGameExecutables.IsSuccess)
            return new GameExecutableFindings(null, null);

        ImmutableArray<GameExecutable> gameExecutables =
            [.. nonFilteredGameExecutables.Value.Where(ge => !GameExecutableFilter.NonGameExecutable(ge))];

        var executables = ReadFileTextWhereNeeded(executableDirectory, gameExecutables);
        var dlls = ReadDllsWhereNeeded(executableDirectory, executables);

        return new GameExecutableFindings(
            GameArchitectureResolver.Resolve(executables),
            GameGraphicsApiFamilyResolver.Resolve(executables, dlls));
    }

    private ImmutableArray<GameExecutable> ReadFileTextWhereNeeded(string executableDirectory,
        ImmutableArray<GameExecutable> executables)
    {
        var executablesNeedingFileText = GameGraphicsApiFamilyResolver.GetExecutablesNeedingFileText(executables);

        if (executablesNeedingFileText.IsEmpty)
            return executables;

        var inspectedExecutables = ImmutableArray.CreateBuilder<GameExecutable>(executables.Length);

        foreach (var executable in executables)
        {
            var namedLibraries = _gameExecutableReader.ReadGraphicsLibrariesNamedInFile(executableDirectory,
                executable.Filename);

            inspectedExecutables.Add(namedLibraries.IsSuccess
                ? executable with { GraphicsLibrariesNamedInFile = namedLibraries.Value }
                : executable);
        }

        return inspectedExecutables.MoveToImmutable();
    }

    private ImmutableArray<GameDll> ReadDllsWhereNeeded(string executableDirectory,
        ImmutableArray<GameExecutable> executables)
    {
        if (!GameGraphicsApiFamilyResolver.NeedsGameDlls(executables))
            return [];

        var gameDlls = _gameExecutableReader.ReadGameDlls(executableDirectory);

        if (!gameDlls.IsSuccess)
            return [];

        var dllsNeedingFileText = GameGraphicsApiFamilyResolver.GetDllsNeedingFileText(gameDlls.Value);

        if (dllsNeedingFileText.IsEmpty)
            return gameDlls.Value;

        var inspectedDlls = ImmutableArray.CreateBuilder<GameDll>(gameDlls.Value.Length);

        foreach (var dll in gameDlls.Value)
        {
            inspectedDlls.Add(dllsNeedingFileText.Contains(dll)
                ? ReadFileText(executableDirectory, dll)
                : dll);
        }

        return inspectedDlls.MoveToImmutable();
    }

    private GameDll ReadFileText(string executableDirectory, GameDll dll)
    {
        var namedLibraries = _gameExecutableReader.ReadGraphicsLibrariesNamedInFile(executableDirectory, dll.Filename);

        return namedLibraries.IsSuccess
            ? dll with { GraphicsLibrariesNamedInFile = namedLibraries.Value }
            : dll;
    }
}
