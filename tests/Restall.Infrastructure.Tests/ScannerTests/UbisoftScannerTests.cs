// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Tests.Fakes;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class UbisoftScannerTests : IDisposable
{
    private const string InstallsKeyPath = @"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs";

    private const string UninstallKeyPrefix =
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Uplay Install ";

    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;
    private readonly FakeRegistryReader _registryReader = new();
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void CheckAvailability_NoKey_ReturnsNotFound()
    {
        // Arrange
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.NotFound, actual.Presence);
    }

    [Fact]
    public void CheckAvailability_KeyExists_ReturnsFound()
    {
        // Arrange
        _registryReader.ReturnLocalMachineKey(InstallsKeyPath, CreateGamesKey());
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.Found, actual.Presence);
    }

    [Fact]
    public async Task ScanAsync_GameFolderMissing_IgnoresGame()
    {
        // Arrange
        var missingPath = Path.Combine(_root, "Installs", "Missing");
        _registryReader.ReturnLocalMachineKey(InstallsKeyPath,
            CreateGamesKey(CreateGameKey("420", "Assassin's Creed Unity", missingPath)));
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_UninstallEntryExists_UsesDisplayName()
    {
        // Arrange
        var installPath = CreateGameFolder("ImmortalsFolder");
        _registryReader.ReturnLocalMachineKey(InstallsKeyPath,
            CreateGamesKey(CreateInstallKey("5405", installPath)));
        AddUninstallEntry("5405", "Immortals Fenyx Rising");
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Immortals Fenyx Rising", game.Name);
        Assert.Equal(installPath, game.InstallFolder);
        Assert.Equal(Game.Platform.Ubisoft, game.Platform);
        Assert.Equal("5405", game.PlatformId);
    }

    [Fact]
    public async Task ScanAsync_NoUninstallEntry_UsesFolderName()
    {
        // Arrange
        var installPath = CreateGameFolder("Immortals Fenyx Rising");
        _registryReader.ReturnLocalMachineKey(InstallsKeyPath,
            CreateGamesKey(CreateInstallKey("5405", installPath)));
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        var game = Assert.Single(actual.Value);
        Assert.Equal("Immortals Fenyx Rising", game.Name);
    }

    private UbisoftScanner CreateScanner() =>
        new(NullLogger<UbisoftScanner>.Instance, _registryReader);

    private string CreateGameFolder(string name) =>
        Directory.CreateDirectory(Path.Combine(_root, "Installs", name)).FullName;

    private static RegistryKeySnapshot CreateGamesKey(params RegistryKeySnapshot[] games) =>
        new("Installs", new Dictionary<string, string>(), games);

    private static RegistryKeySnapshot CreateGameKey(string id, string name, string path) =>
        new(id,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["DisplayName"] = name,
                ["InstallDir"] = path,
            }, []);

    private static RegistryKeySnapshot CreateInstallKey(string id, string installDir) =>
        new(id, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["InstallDir"] = installDir }, []);

    private void AddUninstallEntry(string id, string displayName) =>
        _registryReader.ReturnLocalMachineKey(UninstallKeyPrefix + id,
            new RegistryKeySnapshot("Uplay Install " + id,
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["DisplayName"] = displayName },
                []));
}
