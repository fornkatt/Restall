// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.Interfaces.Driven;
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

                if (gameExecutable is not null)
                {
                    LogGameExecutableRead(gameExecutable.Filename, gameExecutable.Architecture,
                        gameExecutable.ImportsGraphicsLibrary);

                    gameExecutables.Add(gameExecutable);
                }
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
                ImportsGraphicsLibrary(stream, headers)),
            Machine.Amd64 => new GameExecutable(Path.GetFileName(filePath), Architecture.X64,
                ImportsGraphicsLibrary(stream, headers)),
            _ => null
        };
    }

    private static bool ImportsGraphicsLibrary(FileStream stream, PEHeaders headers)
    {
        var importTable = headers.PEHeader!.ImportTableDirectory;

        if (importTable.Size == 0 || !headers.TryGetDirectoryOffset(importTable, out var importTableOffset))
            return false;

        Span<byte> importEntry = stackalloc byte[ImportEntrySize];
        Span<byte> libraryName = stackalloc byte[LibraryNameBufferSize];

        for (var index = 0; index < MaxImportedLibraries; index++)
        {
            stream.Position = importTableOffset + (long)index * ImportEntrySize;

            if (stream.ReadAtLeast(importEntry, ImportEntrySize, throwOnEndOfStream: false) < ImportEntrySize)
                return false;
            if (importEntry.IndexOfAnyExcept((byte)0) < 0)
                return false;

            var nameAddress = BinaryPrimitives.ReadInt32LittleEndian(importEntry[ImportEntryNameAddressOffset..]);

            if (!TryGetFileOffset(headers, nameAddress, out var nameOffset))
                continue;

            stream.Position = nameOffset;

            var bytesRead = stream.ReadAtLeast(libraryName, LibraryNameBufferSize, throwOnEndOfStream: false);

            if (IsGraphicsLibraryName(libraryName[..bytesRead]))
                return true;
        }

        return false;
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

    private static bool IsGraphicsLibraryName(ReadOnlySpan<byte> nameBuffer)
    {
        var terminator = nameBuffer.IndexOf((byte)0);

        var name = terminator < 0 ? nameBuffer : nameBuffer[..terminator];

        return Ascii.EqualsIgnoreCase(name, "d3d8.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "d3d9.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "d3d10.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "d3d10_1.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "d3d11.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "d3d12.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "dxgi.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "opengl32.dll"u8)
               || Ascii.EqualsIgnoreCase(name, "vulkan-1.dll"u8);
    }
}
