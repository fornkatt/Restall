// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Scanners.Common;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class SteamNativeBuildFilterTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void IsNativeBuild_OnlyElf_ReturnsTrue()
    {
        // Arrange
        File.WriteAllBytes(Path.Combine(_root, "VampireSurvivors.exe"), "\u007FELF"u8.ToArray());
        ImmutableArray<SteamLaunchOption> options =
            [new("VampireSurvivors.exe", null, "default", "linux", OwnsDlc: false)];

        // Act
        var actual = SteamNativeBuildFilter.IsNativeBuild(_root, options);

        // Assert
        Assert.True(actual);
    }

    [Fact]
    public void IsNativeBuild_ElfAndWindowsExe_ReturnsFalse()
    {
        // Arrange
        File.WriteAllBytes(Path.Combine(_root, "game"), "\u007FELF"u8.ToArray());
        File.WriteAllBytes(Path.Combine(_root, "game.exe"), "MZ"u8.ToArray());
        ImmutableArray<SteamLaunchOption> options =
        [
            new("game", null, "default", "linux", OwnsDlc: false),
            new("game.exe", null, "default", "windows", OwnsDlc: false)
        ];

        // Act
        var actual = SteamNativeBuildFilter.IsNativeBuild(_root, options);

        // Assert
        Assert.False(actual);
    }

}
