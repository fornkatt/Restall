// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Helpers;


namespace Restall.Infrastructure.Tests.HelperTests;

public class HeroicLayoutTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void FindRoot_FlatpakExists_ReturnsFlatpakPath()
    {
        // Arrange
        var hostFolders = CreateHostFolders();
        var expected = CreateFolder(Path.Combine(hostFolders.UserProfile, ".var", "app",
            "com.heroicgameslauncher.hgl", "config", "heroic"));
        // Act
        var actual = HeroicLayout.FindRoot(hostFolders);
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
