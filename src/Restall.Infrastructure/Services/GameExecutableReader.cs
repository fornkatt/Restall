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
    private const int MaxImportedLibraries = 512;
    private const int ImportEntrySize = 20;
    private const int ImportEntryNameAddressOffset = 12;
    private const int LibraryNameBufferSize = 16;
    private const int DelayLoadEntrySize = 32;
    private const int DelayLoadEntryNameAddressOffset = 4;
    private const int DelayLoadEntryUsesRelativeAddresses = 1;

    private static readonly EnumerationOptions s_anyCasing = new() { MatchCasing = MatchCasing.CaseInsensitive };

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

    private static GameExecutable? ReadGameExecutable(string filePath)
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
            Machine.I386 => new GameExecutable(Path.GetFileName(filePath), Architecture.X32,
                ReadImportedGraphicsLibraries(stream, headers)),
            Machine.Amd64 => new GameExecutable(Path.GetFileName(filePath), Architecture.X64,
                ReadImportedGraphicsLibraries(stream, headers)),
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
}
