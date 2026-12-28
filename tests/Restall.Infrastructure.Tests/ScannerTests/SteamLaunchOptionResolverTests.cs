// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Scanners.Common;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class SteamLaunchOptionResolverTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void ResolveLaunchExecutable_DefaultAndOtherOption_ReturnsDefault()
    {
        // Arrange
        WriteWindowsExe("Benchmark.exe");
        WriteWindowsExe("Game.exe");
        ImmutableArray<SteamLaunchOption> options =
        [
            new("Benchmark.exe", null, "option1", "windows", OwnsDlc: false),
            new("Game.exe", null, "default", "windows", OwnsDlc: false)
        ];

        // Act
        var actual = SteamLaunchOptionResolver.ResolveLaunchExecutable(_root, options);

        // Assert
        Assert.Equal(Path.Combine(_root, "Game.exe"), actual);
    }

    [Fact]
    public void ResolveLaunchExecutable_BackslashSubfolder_ReturnsNativePath()
    {
        // Arrange
        WriteWindowsExe(Path.Combine("bin", "Win64", "Game.exe"));
        ImmutableArray<SteamLaunchOption> options =
            [new(@"\bin\Win64\Game.exe",
                null,
                "default",
                "windows",
                OwnsDlc: false)];

        // Act
        var actual = SteamLaunchOptionResolver.ResolveLaunchExecutable(_root, options);

        // Assert
        Assert.Equal(Path.Combine(_root, "bin", "Win64", "Game.exe"), actual);
    }
    [Fact]
    public void ResolveLaunchExecutable_OnlyOwnsDlcOption_ReturnsNull()
    {
        // Arrange
        WriteWindowsExe("ArtBook.exe");
        ImmutableArray<SteamLaunchOption> options =
            [new("ArtBook.exe",
                null,
                "default",
                "windows",
                OwnsDlc: true)];

        // Act
        var actual = SteamLaunchOptionResolver.ResolveLaunchExecutable(_root, options);

        // Assert
        Assert.Null(actual);
    }
    [Fact]
    public void ResolveLaunchExecutable_DefaultIsBatchFile_ReturnsOtherExe()
    {
        // Arrange
        File.WriteAllText(Path.Combine(_root, "start.bat"), "@echo off");
        WriteWindowsExe("Game.exe");
        ImmutableArray<SteamLaunchOption> options =
        [
            new("start.bat", null, "default", "windows", OwnsDlc: false),
            new("Game.exe", null, "option1", "windows", OwnsDlc: false)
        ];

        // Act
        var actual = SteamLaunchOptionResolver.ResolveLaunchExecutable(_root, options);

        // Assert
        Assert.Equal(Path.Combine(_root, "Game.exe"), actual);
    }
    [Fact]
    public void ResolveLaunchExecutable_DefaultIsLinuxBuild_ReturnsWindowsExe()
    {
        // Arrange
        File.WriteAllBytes(Path.Combine(_root, "game"), "\u007FELF"u8.ToArray());
        WriteWindowsExe("game.exe");
        ImmutableArray<SteamLaunchOption> options =
        [
            new("game", null, "default", "linux", OwnsDlc: false),
            new("game.exe", null, "option1", "windows", OwnsDlc: false)
        ];

        // Act
        var actual = SteamLaunchOptionResolver.ResolveLaunchExecutable(_root, options);

        // Assert
        Assert.Equal(Path.Combine(_root, "game.exe"), actual);
    }
    [Fact]
    public void ResolveLaunchExecutable_FileNotOnDisk_ReturnsNull()
    {
        // Arrange
        ImmutableArray<SteamLaunchOption> options =
            [new("Game.exe", null, "default", "windows", OwnsDlc: false)];

        // Act
        var actual = SteamLaunchOptionResolver.ResolveLaunchExecutable(_root, options);

        // Assert
        Assert.Null(actual);
    }

    private void WriteWindowsExe(string relativePath)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, "MZ"u8.ToArray());
    }
}
