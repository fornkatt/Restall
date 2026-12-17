// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Common;
using Restall.Domain.Common.Enums;
using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Reflection.PortableExecutable;
using System.Text;

namespace Restall.Infrastructure.Services;

internal sealed partial class GameExecutableReader : IGameExecutableReader
{
    internal const int FileChunkSize = 64 * 1024;

    private const int MaxImportedLibraries = 512;
    private const int ImportEntrySize = 20;
    private const int ImportEntryNameAddressOffset = 12;
    private const int LibraryNameBufferSize = 16;
    private const int DelayLoadEntrySize = 32;
    private const int DelayLoadEntryNameAddressOffset = 4;
    private const int DelayLoadEntryUsesRelativeAddresses = 1;
    private const int LowerCaseOffset = 'a' - 'A';

    private static readonly EnumerationOptions s_anyCasing = new() { MatchCasing = MatchCasing.CaseInsensitive };

    private static readonly ImmutableArray<SearchedLibrary> s_searchedLibraries =
    [
        .. GraphicsLibrary.All.Select(graphicsLibrary => new SearchedLibrary(graphicsLibrary,
            Encoding.ASCII.GetBytes(graphicsLibrary.Filename.ToLowerInvariant()),
            Encoding.Unicode.GetBytes(graphicsLibrary.Filename.ToLowerInvariant())))
    ];

    private static readonly int s_longestSearchedNameLength =
        s_searchedLibraries.Max(searchedLibrary => searchedLibrary.Utf16Name.Length);

    private readonly ILogger<GameExecutableReader> _logger;

    public GameExecutableReader(
        ILogger<GameExecutableReader> logger)
    {
        _logger = logger;
    }

    public Result<ImmutableArray<GameExecutable>> ReadGameExecutables(string executableDirectory)
    {
        var gameExecutables = ImmutableArray.CreateBuilder<GameExecutable>();

        try
        {
            foreach (var filePath in Directory.EnumerateFiles(executableDirectory, "*.exe", s_anyCasing))
            {
                var gameExecutable = ReadGameExecutable(filePath);

                if (gameExecutable is null)
                    continue;

                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    var libraryNames = gameExecutable.ImportedGraphicsLibraries.Select(l => l.Filename);

                    LogGameExecutableRead(gameExecutable.Filename, gameExecutable.Architecture,
                        string.Join(", ", libraryNames));
                }

                gameExecutables.Add(gameExecutable);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            LogGameExecutablesReadFailure(executableDirectory, ex);

            return Result<ImmutableArray<GameExecutable>>.Error(errorType: ErrorType.PermissionDenied, exception: ex);
        }
        catch (IOException ex)
        {
            LogGameExecutablesReadFailure(executableDirectory, ex);

            return Result<ImmutableArray<GameExecutable>>.Error(errorType: ErrorType.FileSystemError, exception: ex);
        }

        return Result<ImmutableArray<GameExecutable>>.Success(gameExecutables.DrainToImmutable());
    }

    public Result<ImmutableArray<GameDll>> ReadGameDlls(string executableDirectory)
    {
        var gameDlls = ImmutableArray.CreateBuilder<GameDll>();

        try
        {
            foreach (var filePath in Directory.EnumerateFiles(executableDirectory, "*.dll", s_anyCasing))
            {
                var gameDll = ReadGameDll(filePath);

                if (gameDll is null)
                    continue;

                if (!gameDll.ImportedGraphicsLibraries.IsEmpty && _logger.IsEnabled(LogLevel.Debug))
                {
                    var libraryNames = gameDll.ImportedGraphicsLibraries.Select(l => l.Filename);

                    LogGameDllRead(gameDll.Filename, gameDll.Architecture, string.Join(", ", libraryNames));
                }

                gameDlls.Add(gameDll);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            LogGameDllsReadFailure(executableDirectory, ex);

            return Result<ImmutableArray<GameDll>>.Error(errorType: ErrorType.PermissionDenied, exception: ex);
        }
        catch (IOException ex)
        {
            LogGameDllsReadFailure(executableDirectory, ex);

            return Result<ImmutableArray<GameDll>>.Error(errorType: ErrorType.FileSystemError, exception: ex);
        }

        return Result<ImmutableArray<GameDll>>.Success(gameDlls.DrainToImmutable());
    }


    public Result<ImmutableArray<GraphicsLibrary>> ReadGraphicsLibrariesNamedInFile(string executableDirectory,
        string filename)
    {
        var filePath = Path.Combine(executableDirectory, filename);

        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete, bufferSize: 0, FileOptions.SequentialScan);

            var namedLibraries = SearchFileForGraphicsLibraryNames(stream);

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                var libraryNames = namedLibraries.Select(l => l.Filename);

                LogGraphicsLibrariesNamedInFile(filename, string.Join(", ", libraryNames));
            }

            return Result<ImmutableArray<GraphicsLibrary>>.Success(namedLibraries);
        }
        catch (UnauthorizedAccessException ex)
        {
            LogGraphicsLibraryNamesReadFailure(filePath, ex);

            return Result<ImmutableArray<GraphicsLibrary>>.Error(errorType: ErrorType.PermissionDenied, exception: ex);
        }
        catch (IOException ex)
        {
            LogGraphicsLibraryNamesReadFailure(filePath, ex);

            return Result<ImmutableArray<GraphicsLibrary>>.Error(errorType: ErrorType.FileSystemError, exception: ex);
        }
    }

    private static GameExecutable? ReadGameExecutable(string filePath) =>
        ReadNativeBinary(filePath) is { } nativeBinary
            ? new GameExecutable(Path.GetFileName(filePath), nativeBinary.Architecture,
                nativeBinary.ImportedGraphicsLibraries, [])
            : null;

    private static GameDll? ReadGameDll(string filePath) =>
        ReadNativeBinary(filePath) is { } nativeBinary
            ? new GameDll(Path.GetFileName(filePath), nativeBinary.Architecture,
                nativeBinary.ImportedGraphicsLibraries, [])
            : null;

    private static NativeBinary? ReadNativeBinary(string filePath)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        PEHeaders headers;

        try
        {
            headers = new PEHeaders(stream);
        }
        catch (BadImageFormatException)
        {
            return null;
        }

        if (headers.PEHeader is null || headers.CorHeader is not null)
            return null;

        return headers.CoffHeader.Machine switch
        {
            Machine.I386 => new NativeBinary(Architecture.X32, ReadImportedGraphicsLibraries(stream, headers)),
            Machine.Amd64 => new NativeBinary(Architecture.X64, ReadImportedGraphicsLibraries(stream, headers)),
            _ => null
        };
    }

    private static ImmutableArray<GraphicsLibrary> ReadImportedGraphicsLibraries(FileStream stream,
        PEHeaders headers)
    {
        var graphicsLibraries = ImmutableArray.CreateBuilder<GraphicsLibrary>();

        AddImportTableLibraries(graphicsLibraries, stream, headers);
        AddDelayLoadTableLibraries(graphicsLibraries, stream, headers);

        return graphicsLibraries.DrainToImmutable();
    }

    private static void AddImportTableLibraries(ImmutableArray<GraphicsLibrary>.Builder graphicsLibraries,
        FileStream stream, PEHeaders headers)
    {
        var importTable = headers.PEHeader!.ImportTableDirectory;

        if (importTable.Size == 0 || !headers.TryGetDirectoryOffset(importTable, out var importTableOffset))
            return;

        Span<byte> importEntry = stackalloc byte[ImportEntrySize];

        for (var index = 0; index < MaxImportedLibraries; index++)
        {
            stream.Position = importTableOffset + (long)index * ImportEntrySize;

            if (stream.ReadAtLeast(importEntry, ImportEntrySize, throwOnEndOfStream: false) < ImportEntrySize)
                return;
            if (importEntry.IndexOfAnyExcept((byte)0) < 0)
                return;

            var nameAddress = BinaryPrimitives.ReadInt32LittleEndian(importEntry[ImportEntryNameAddressOffset..]);

            AddGraphicsLibraryNamedAt(graphicsLibraries, stream, headers, nameAddress);
        }
    }

    private static void AddDelayLoadTableLibraries(ImmutableArray<GraphicsLibrary>.Builder graphicsLibraries,
        FileStream stream, PEHeaders headers)
    {
        var delayLoadTable = headers.PEHeader!.DelayImportTableDirectory;

        if (delayLoadTable.Size == 0 || !headers.TryGetDirectoryOffset(delayLoadTable, out var delayLoadTableOffset))
            return;

        Span<byte> delayLoadEntry = stackalloc byte[DelayLoadEntrySize];

        for (var index = 0; index < MaxImportedLibraries; index++)
        {
            stream.Position = delayLoadTableOffset + (long)index * DelayLoadEntrySize;

            if (stream.ReadAtLeast(delayLoadEntry, DelayLoadEntrySize, throwOnEndOfStream: false) < DelayLoadEntrySize)
                return;
            if (delayLoadEntry.IndexOfAnyExcept((byte)0) < 0)
                return;

            var attributes = BinaryPrimitives.ReadInt32LittleEndian(delayLoadEntry);

            if ((attributes & DelayLoadEntryUsesRelativeAddresses) == 0)
                continue;

            var nameAddress =
                BinaryPrimitives.ReadInt32LittleEndian(delayLoadEntry[DelayLoadEntryNameAddressOffset..]);

            AddGraphicsLibraryNamedAt(graphicsLibraries, stream, headers, nameAddress);
        }
    }

    private static void AddGraphicsLibraryNamedAt(ImmutableArray<GraphicsLibrary>.Builder graphicsLibraries,
        FileStream stream, PEHeaders headers, int nameAddress)
    {
        if (!TryGetFileOffset(headers, nameAddress, out var nameOffset))
            return;

        Span<byte> nameBuffer = stackalloc byte[LibraryNameBufferSize];

        stream.Position = nameOffset;

        var bytesRead = stream.ReadAtLeast(nameBuffer, LibraryNameBufferSize, throwOnEndOfStream: false);
        var name = nameBuffer[..bytesRead];
        var terminator = name.IndexOf((byte)0);

        if (terminator >= 0)
            name = name[..terminator];

        foreach (var graphicsLibrary in GraphicsLibrary.All)
        {
            if (Ascii.EqualsIgnoreCase(name, graphicsLibrary.Filename)
                && !graphicsLibraries.Contains(graphicsLibrary))
                graphicsLibraries.Add(graphicsLibrary);
        }
    }

    private static ImmutableArray<GraphicsLibrary> SearchFileForGraphicsLibraryNames(FileStream stream)
    {
        var namedLibraries = ImmutableArray.CreateBuilder<GraphicsLibrary>();
        var maxCarriedLength = s_longestSearchedNameLength - 1;
        var buffer = new byte[maxCarriedLength + FileChunkSize];
        var carriedLength = 0;

        while (true)
        {
            var bytesRead = stream.Read(buffer, carriedLength, FileChunkSize);

            if (bytesRead == 0)
                return namedLibraries.DrainToImmutable();

            var chunk = buffer.AsSpan(0, carriedLength + bytesRead);

            LowerAsciiLetters(chunk[carriedLength..]);
            AddGraphicsLibrariesNamedInChunk(namedLibraries, chunk);

            carriedLength = Math.Min(maxCarriedLength, chunk.Length);
            chunk[^carriedLength..].CopyTo(buffer);
        }
    }

    private static void LowerAsciiLetters(Span<byte> bytes)
    {
        for (var index = 0; index < bytes.Length; index++)
        {
            if (bytes[index] is >= (byte)'A' and <= (byte)'Z')
                bytes[index] += LowerCaseOffset;
        }
    }

    private static void AddGraphicsLibrariesNamedInChunk(ImmutableArray<GraphicsLibrary>.Builder namedLibraries,
        ReadOnlySpan<byte> lowerCaseChunk)
    {
        foreach (var searchedLibrary in s_searchedLibraries)
        {
            if (namedLibraries.Contains(searchedLibrary.Library))
                continue;
            if (lowerCaseChunk.IndexOf(searchedLibrary.AsciiName) >= 0
                || lowerCaseChunk.IndexOf(searchedLibrary.Utf16Name) >= 0)
                namedLibraries.Add(searchedLibrary.Library);
        }
    }

    private static bool TryGetFileOffset(PEHeaders headers, int address, out long fileOffset)
    {
        fileOffset = 0;

        var sectionIndex = headers.GetContainingSectionIndex(address);

        if (sectionIndex < 0)
            return false;

        var section = headers.SectionHeaders[sectionIndex];

        fileOffset = (long)address - section.VirtualAddress + section.PointerToRawData;

        return true;
    }

    private sealed record NativeBinary(
        Architecture Architecture,
        ImmutableArray<GraphicsLibrary> ImportedGraphicsLibraries);

    private sealed record SearchedLibrary(GraphicsLibrary Library, byte[] AsciiName, byte[] Utf16Name);
}
