// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Domain.Common.Enums;
using Restall.Infrastructure.Services;
using System.Buffers.Binary;
using System.Text;

namespace Restall.Infrastructure.Tests.ServiceTests;

public sealed class GameExecutableReaderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void ReadGameExecutables_FolderWithNativeTextAndManagedExe_ReturnsNativeExeWithGraphicsImport()
    {
        File.WriteAllBytes(Path.Combine(_root, "Game.exe"), CreateNative32BitExecutableImporting("D3D9.DLL"));
        File.WriteAllText(Path.Combine(_root, "Notes.exe"), "This is not an exectuable");
        File.Copy(typeof(GameExecutableReaderTests).Assembly.Location, Path.Combine(_root, "Managed.exe"));
        var sut = new GameExecutableReader(NullLogger<GameExecutableReader>.Instance);

        var actual = sut.ReadGameExecutables(_root);

        var gameExecutable = Assert.Single(actual.Value);
        Assert.Equal("Game.exe", gameExecutable.Filename);
        Assert.Equal(Architecture.X32, gameExecutable.Architecture);
        Assert.True(gameExecutable.ImportsGraphicsLibrary);
    }

    private static byte[] CreateNative32BitExecutableImporting(string libraryName)
    {
        const int PeHeaderOffset = 0x40;
        const int OptionalHeaderOffset = PeHeaderOffset + 24;
        const int SectionHeaderOffset = OptionalHeaderOffset + 0xE0;
        const int SectionAddress = 0x2000;
        const int SectionFileOffset = 0x200;
        const int LibraryNameOffsetInSection = 0x28;
        var file = new byte[0x400];
        var bytes = file.AsSpan();

        "MZ"u8.CopyTo(bytes);

        BinaryPrimitives.WriteInt32LittleEndian(bytes[0x3C..], PeHeaderOffset);

        "PE\0\0"u8.CopyTo(bytes[PeHeaderOffset..]);

        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(PeHeaderOffset + 4)..], 0x014C);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(PeHeaderOffset + 6)..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(PeHeaderOffset + 20)..], 0xE0);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[(PeHeaderOffset + 22)..], 0x0102);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes[OptionalHeaderOffset..], 0x010B);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(OptionalHeaderOffset + 92)..], 16);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(OptionalHeaderOffset + 104)..], SectionAddress);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(OptionalHeaderOffset + 108)..], 40);

        ".idata"u8.CopyTo(bytes[SectionHeaderOffset..]);

        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(SectionHeaderOffset + 8)..], 0x200);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(SectionHeaderOffset + 12)..], SectionAddress);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(SectionHeaderOffset + 16)..], 0x200);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(SectionHeaderOffset + 20)..], SectionFileOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[(SectionFileOffset + 12)..],
            SectionAddress + LibraryNameOffsetInSection);

        Encoding.ASCII.GetBytes(libraryName).CopyTo(bytes[(SectionFileOffset + LibraryNameOffsetInSection)..]);

        return file;
    }
}
