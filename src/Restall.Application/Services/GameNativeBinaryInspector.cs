// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Stores;
using System.Collections.Immutable;

namespace Restall.Application.Services;

public sealed class GameNativeBinaryInspector
{
    private readonly IGameNativeBinaryReader _gameNativeBinaryReader;
    private readonly GameManifestCatalog _gameManifestCatalog;
    public GameNativeBinaryInspector(
        IGameNativeBinaryReader gameNativeBinaryReader,
        GameManifestCatalog gameManifestCatalog)
    {
        _gameNativeBinaryReader = gameNativeBinaryReader;
        _gameManifestCatalog = gameManifestCatalog;
    }

    public GameNativeBinaryFindings Inspect(string executableDirectory)
    {
        var nonFilteredGameExecutables = _gameNativeBinaryReader.ReadGameExecutables(executableDirectory);

        if (nonFilteredGameExecutables is null)
            return new GameNativeBinaryFindings(null, null, false);

        ImmutableArray<GameExecutable> gameExecutables =
        [.. nonFilteredGameExecutables.Value.Where(ge => !GameExecutableFilter.NonGameExecutable(ge,
            _gameManifestCatalog.NonGameExecutableRules))];

        var executables = ReadFileTextWhereNeeded(executableDirectory, gameExecutables);
        var dlls = ReadDllsWhereNeeded(executableDirectory, executables);

        return new GameNativeBinaryFindings(
            GameArchitectureResolver.Resolve(executables),
            GameGraphicsApiFamilyResolver.Resolve(executables, dlls),
            GameGraphicsApiFamilyResolver.MayUseD3D9(executables, dlls));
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
            var namedLibraries = _gameNativeBinaryReader.ReadGraphicsLibrariesNamedInFile(executableDirectory,
                executable.Filename);

            inspectedExecutables.Add(namedLibraries is not null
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

        var gameDlls = _gameNativeBinaryReader.ReadGameDlls(executableDirectory);

        if (gameDlls is null)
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
        var namedLibraries =
            _gameNativeBinaryReader.ReadGraphicsLibrariesNamedInFile(executableDirectory, dll.Filename);

        return namedLibraries is not null
            ? dll with { GraphicsLibrariesNamedInFile = namedLibraries.Value }
            : dll;
    }
}
