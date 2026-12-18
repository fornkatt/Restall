// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Domain.Common;
using Restall.Domain.Common.Enums;
using Restall.Infrastructure.Services;
using System.Buffers.Binary;
using System.Text;

namespace Restall.Infrastructure.Tests.ServiceTests;

public sealed class GameNativeBinaryReaderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void ReadGameExecutables_FolderWithNativeTextAndManagedExe_ReturnsNativeExeWithGraphicsImport()
    {
        File.WriteAllBytes(Path.Combine(_root, "Game.exe"), CreateNative32BitExecutableImporting("D3D9.DLL"));
        File.WriteAllText(Path.Combine(_root, "Notes.exe"), "This is not an exectuable");
        File.Copy(typeof(GameNativeBinaryReaderTests).Assembly.Location, Path.Combine(_root, "Managed.exe"));
        var sut = new GameNativeBinaryReader(NullLogger<GameNativeBinaryReader>.Instance);

        var actual = sut.ReadGameExecutables(_root);

        var gameExecutable = Assert.Single(Assert.NotNull(actual));
        Assert.Equal("Game.exe", gameExecutable.Filename);
        Assert.Equal(Architecture.X32, gameExecutable.Architecture);
        Assert.True(gameExecutable.ImportsGraphicsLibrary);
    }

    [Fact]
    public void ReadGameExecutables_ExeImportsD3D9AndDelayLoadsD3D11_ReturnsBothGraphicsLibraries()
    {
        File.WriteAllBytes(Path.Combine(_root, "Game.exe"),
            CreateNative32BitExecutableImporting("d3d9.dll", delayLoadedLibraryName: "D3D11.dll"));
        var sut = new GameNativeBinaryReader(NullLogger<GameNativeBinaryReader>.Instance);

        var actual = sut.ReadGameExecutables(_root);

        var gameExecutable = Assert.Single(Assert.NotNull(actual));
        GraphicsLibrary[] expected =
        [
            new("d3d9.dll", GraphicsApiFamily.D3D9),
            new("d3d11.dll", GraphicsApiFamily.Dxgi)
        ];
        Assert.Equal(expected, gameExecutable.ImportedGraphicsLibraries);
    }

    [Fact]
    public void ReadGraphicsLibrariesNamedInFile_NameAcrossChunkBoundary_ReturnsLibrary()
    {
        const int bytesBeforeBoundary = 4;
        var fileBytes = new byte[2 * GameNativeBinaryReader.FileChunkSize];
        Encoding.ASCII.GetBytes("d3d12.dll")
            .CopyTo(fileBytes, GameNativeBinaryReader.FileChunkSize - bytesBeforeBoundary);
        File.WriteAllBytes(Path.Combine(_root, "Game.exe"), fileBytes);
        var sut = new GameNativeBinaryReader(NullLogger<GameNativeBinaryReader>.Instance);

        var actual = sut.ReadGraphicsLibrariesNamedInFile(_root, "Game.exe");

        var graphicsLibrary = Assert.Single(Assert.NotNull(actual));
        Assert.Equal(new GraphicsLibrary("d3d12.dll", GraphicsApiFamily.Dxgi), graphicsLibrary);
    }

    private static byte[] CreateNative32BitExecutableImporting(string libraryName,
        string? delayLoadedLibraryName = null)
    {
        const int peHeaderOffset = 0x40;
        const int optionalHeaderOffset = peHeaderOffset + 24;
        const int sectionHeaderOffset = optionalHeaderOffset + 0xE0;
        const int sectionAddress = 0x2000;
        const int sectionFileOffset = 0x200;
        const int libraryNameOffsetInSection = 0x28;
        const int delayLoadTableOffsetInSection = 0x40;
        const int delayLoadedLibraryNameOffsetInSection = 0x80;

        var file = new byte[0x400];
        var bytes = file.AsSpan();

        "MZ"u8.CopyTo(bytes);

        BinaryPrimitives.WriteInt32LittleEndian(bytes[0x3C..], peHeaderOffset);

        "PE\0\0"u8.CopyTo(bytes[peHeaderOffset..]);

        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(peHeaderOffset + 4)..], 0x014C);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(peHeaderOffset + 6)..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(peHeaderOffset + 20)..], 0xE0);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(peHeaderOffset + 22)..], 0x0102);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[optionalHeaderOffset..], 0x010B);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(optionalHeaderOffset + 92)..], 16);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(optionalHeaderOffset + 104)..], sectionAddress);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(optionalHeaderOffset + 108)..], 40);

        ".idata"u8.CopyTo(bytes[sectionHeaderOffset..]);

        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionHeaderOffset + 8)..], 0x200);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionHeaderOffset + 12)..], sectionAddress);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionHeaderOffset + 16)..], 0x200);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionHeaderOffset + 20)..], sectionFileOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionFileOffset + 12)..],
            sectionAddress + libraryNameOffsetInSection);

        Encoding.ASCII.GetBytes(libraryName).CopyTo(bytes[(sectionFileOffset + libraryNameOffsetInSection)..]);

        if (delayLoadedLibraryName is null)
            return file;

        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(optionalHeaderOffset + 200)..],
            sectionAddress + delayLoadTableOffsetInSection);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(optionalHeaderOffset + 204)..], 64);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionFileOffset + delayLoadTableOffsetInSection)..], 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(sectionFileOffset + delayLoadTableOffsetInSection + 4)..],
            sectionAddress + delayLoadedLibraryNameOffsetInSection);

        Encoding.ASCII.GetBytes(delayLoadedLibraryName)
            .CopyTo(bytes[(sectionFileOffset + delayLoadedLibraryNameOffsetInSection)..]);

        return file;
    }
}
