// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Services;

namespace Restall.Infrastructure.Tests.HelperTests;

public class SteamLayoutTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void FindRoot_DotSteamExists_ReturnsDotSteamPath()
    {
        // Arrange
        var hostFolders = CreateHostFolders();
        var expected = CreateFolder(Path.Combine(hostFolders.UserProfile, ".steam", "steam"));
        // Act
        var actual = SteamLayout.FindRoot(hostFolders, new EmptyRegistryReader());
        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void FindRoot_FlatpakExists_ReturnsFlatpakPath()
    {
        // Arrange
        var hostFolders = CreateHostFolders();
        var expected = CreateFolder(Path.Combine(hostFolders.UserProfile, ".var", "app", "com.valvesoftware.Steam",
            ".local", "share", "Steam"));
        // Act
        var actual = SteamLayout.FindRoot(hostFolders, new EmptyRegistryReader());
        // Assert
        Assert.Equal(expected, actual);
    }
    [Fact]
    public void FindRoot_OnlyDataHomeExists_ReturnsDataHomePath()
    {
        // Arrange
        var hostFolders = CreateHostFolders();
        var expected = CreateFolder(Path.Combine(hostFolders.DataHome, "Steam"));
        // Act
        var actual = SteamLayout.FindRoot(hostFolders, new EmptyRegistryReader());
        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void FindRoot_NothingExists_ReturnsFirstCandidate()
    {
        // Arrange
        var hostFolders = CreateHostFolders();
        var expected = Path.Combine(hostFolders.UserProfile, ".steam", "steam");
        // Act
        var actual = SteamLayout.FindRoot(hostFolders, new EmptyRegistryReader());
        // Assert
        Assert.Equal(expected, actual);
    }

    private HostFolders CreateHostFolders() =>
        new(UserProfile: _root,
            ConfigHome: Path.Combine(_root, ".config"),
            DataHome: Path.Combine(_root, ".local", "share"),
            ProgramData: _root,
            RoamingAppData: _root);

    private static string CreateFolder(string path) => Directory.CreateDirectory(path).FullName;
}
