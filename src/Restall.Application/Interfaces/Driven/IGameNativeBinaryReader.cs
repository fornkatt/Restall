// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Domain.Common;
using System.Collections.Immutable;

namespace Restall.Application.Interfaces.Driven;

public interface IGameNativeBinaryReader
{
    /// <summary>
    /// Reads the native 32-bit and 64-bit executables that sit directly in a folder.
    /// <br/>
    /// <br/>
    /// Managed (.NET) executables and files that aren't executables are left out.
    /// </summary>
    /// <param name="executableDirectory">The directory where the game's executable resides.</param>
    /// <returns>The executables, or null when the folder or one of its executables can't be read.</returns>
    ImmutableArray<GameExecutable>? ReadGameExecutables(string executableDirectory);

    /// <summary>
    /// Reads the native 32-bit and 64-bit DLLs that sit directly in a folder.
    /// <br/>
    /// <br/>
    /// Managed (.NET) DLLs and files that aren't DLLs are left out.
    /// </summary>
    /// <param name="executableDirectory">The directory where the game's executable resides.</param>
    /// <returns>The DLLs, or null when the folder or one of its DLLs can't be read.</returns>
    ImmutableArray<GameDll>? ReadGameDlls(string executableDirectory);

    /// <summary>
    /// Reads which graphics libraries an executable or DLL names anywhere in its file, not only in its import tables.
    /// <br/>
    /// <br/>
    /// A name in the file shows that the file can load that library, not that it does.
    /// </summary>
    /// <param name="executableDirectory">The directory where the game's executable resides.</param>
    /// <param name="filename">The file name of the executable or DLL to read.</param>
    /// <returns>The named graphics libraries, or null when the file can't be read.</returns>
    ImmutableArray<GraphicsLibrary>? ReadGraphicsLibrariesNamedInFile(string executableDirectory,
        string filename);
}
