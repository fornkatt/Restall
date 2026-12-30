// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Application.Stores;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using System.Text.Json;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class EpicScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;

    private string ManifestsFolder =>
        Path.Combine(_root, "ProgramData", "Epic", "EpicGamesLauncher", "Data", "Manifests");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void CheckAvailability_NoEpicFolder_ReturnsNotFound()
    {
        // Arrange
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.NotFound, actual.Presence);
    }

    [Fact]
    public void CheckAvailability_EpicFolderExists_ReturnsFound()
    {
        // Arrange
        Directory.CreateDirectory(ManifestsFolder);
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.Found, actual.Presence);
    }

    [Fact]
    public async Task ScanAsync_ValidManifest_ReturnsSuccessWithGame()
    {
        // Arrange
        var installPath = CreateGameFolder("Fortnite");
        WriteManifest("Fortnite.item", "Fortnite", installPath, "FortniteApp");
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Fortnite", game.Name);
        Assert.Equal("FortniteApp", game.PlatformId);
        Assert.Equal(Game.Platform.Epic, game.Platform);
        Assert.Equal(installPath, game.InstallFolder);
    }

    [Fact]
    public async Task ScanAsync_NoManifests_ReturnsSuccessWithNoGames()
    {
        // Arrange
        Directory.CreateDirectory(ManifestsFolder);
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_ManifestWithoutDisplayName_ReturnsPartial()
    {
        // Arrange
        var installPath = CreateGameFolder("AlanWake2");
        WriteManifest("AlanWake2.item", "", installPath, "AlanWake2App");
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsPartial);
        Assert.Equal(WarningType.GameScanEntriesSkipped, actual.WarningType);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_BrokenManifest_ReturnsPartial()
    {
        // Arrange
        Directory.CreateDirectory(ManifestsFolder);
        await File.WriteAllTextAsync(Path.Combine(ManifestsFolder, "broken.item"), "this is not json",
            TestContext.Current.CancellationToken);
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsPartial);
        Assert.Equal(WarningType.GameScanEntriesSkipped, actual.WarningType);
    }

    private EpicScanner CreateScanner() =>
        new(NullLogger<EpicScanner>.Instance, CreateHostFolders(), new GameManifestCatalog());

    private HostFolders CreateHostFolders() =>
        new(UserProfile: _root,
            ProgramData: Path.Combine(_root, "ProgramData"),
            RoamingAppData: _root);

    private string CreateGameFolder(string name) =>
        Directory.CreateDirectory(Path.Combine(_root, "Games", name)).FullName;

    private void WriteManifest(string fileName, string displayName, string installLocation, string appName)
    {
        Directory.CreateDirectory(ManifestsFolder);
        var json = JsonSerializer.Serialize(new
        {
            DisplayName = displayName,
            InstallLocation = installLocation,
            AppName = appName
        });
        File.WriteAllText(Path.Combine(ManifestsFolder, fileName), json);
    }
}
