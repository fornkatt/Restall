// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Domain.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Application.Helpers;

internal static class GameArchitectureResolver
{
    internal static Architecture? Resolve(ImmutableArray<GameExecutable> executables) =>
        GetSharedArchitecture(executables) ?? GetSharedArchitectureOfGraphicsExecutables(executables);

    private static Architecture? GetSharedArchitecture(ImmutableArray<GameExecutable> executables)
    {
        Architecture? sharedArchitecture = null;

        foreach (var executable in executables)
        {
            if (IsNonGameExecutable(executable))
                continue;
            if (sharedArchitecture is not null && sharedArchitecture != executable.Architecture)
                return null;

            sharedArchitecture = executable.Architecture;
        }

        return sharedArchitecture;
    }

    private static Architecture? GetSharedArchitectureOfGraphicsExecutables(
        ImmutableArray<GameExecutable> executables)
    {
        Architecture? sharedArchitecture = null;

        foreach (var executable in executables)
        {
            if (IsNonGameExecutable(executable) || !executable.ImportsGraphicsLibrary)
                continue;
            if (sharedArchitecture is not null && sharedArchitecture != executable.Architecture)
                return null;

            sharedArchitecture = executable.Architecture;
        }

        return sharedArchitecture;
    }

    private static bool IsNonGameExecutable(GameExecutable executable) =>
        GameExecutableFilter.NonGameExecutable(Path.GetFileNameWithoutExtension(executable.Filename));
}
