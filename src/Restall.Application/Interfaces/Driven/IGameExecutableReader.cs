// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Domain.Common;
using System.Collections.Immutable;

namespace Restall.Application.Interfaces.Driven;

public interface IGameExecutableReader
{
    /// <summary>
    /// Reads the native 32-bit and 64-bit executables that sit directly in a folder.
    /// <br/>
    /// <br/>
    /// Managed (.NET) executables and files that aren't executables are left out.
    /// </summary>
    /// <param name="executableDirectory">The directory where the game's executable resides.</param>
    /// <para>
    /// Possible ResultErrors:
    /// <br/>
    /// <see cref="ErrorType.PermissionDenied"/>
    /// <br/>
    /// <see cref="ErrorType.FileSystemError"/>
    /// </para>
    Result<ImmutableArray<GameExecutable>> ReadGameExecutables(string executableDirectory);

    /// <summary>
    /// Reads which graphics libraries an executable names anywhere in its file, not only in its import tables.
    /// <br/>
    /// <br/>
    /// A name in the file shows that the executable can load that library, not that it does.
    /// </summary>
    /// <param name="executableDirectory">The directory where the game's executable resides.</param>
    /// <param name="executableFilename">The file name of the executable to read.</param>
    /// <para>
    /// Possible ResultErrors:
    /// <br/>
    /// <see cref="ErrorType.PermissionDenied"/>
    /// <br/>
    /// <see cref="ErrorType.FileSystemError"/>
    /// </para>
    Result<ImmutableArray<GraphicsLibrary>> ReadGraphicsLibrariesNamedInFile(string executableDirectory,
        string executableFilename);
}
