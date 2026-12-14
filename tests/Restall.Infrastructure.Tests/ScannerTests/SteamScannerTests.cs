// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Services;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class SteamScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;
    private string SteamRoot => Path.Combine(_root, ".steam", "steam");
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void CheckAvailability_NoSteamFolder_ReturnsNotFound()
    {
        // Arrange
        var sut = CreateScanner();
        // Act
        var actual = sut.CheckAvailability();
        // Assert
        Assert.Equal(SourcePresence.NotFound, actual.Presence);
    }

    [Fact]
    public void CheckAvailability_SteamFolderExists_ReturnsFound()
    {
        // Arrange
        Directory.CreateDirectory(SteamRoot);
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
        CreateInstalledGame("620", "Portal 2", "Portal 2");
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Portal 2", game.Name);
        Assert.Equal("620", game.PlatformId);
        Assert.Equal(Path.Combine(SteamRoot, "steamapps", "common", "Portal 2"), game.InstallFolder);
    }

    [Fact]
    public async Task ScanAsync_NoManifests_ReturnsSuccessWithNoGames()
    {
        // Arrange
        Directory.CreateDirectory(Path.Combine(SteamRoot, "steamapps"));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_ManifestWithoutName_ReturnsPartialWithOtherGames()
    {
        // Arrange
        CreateInstalledGame("620", "Portal 2", "Portal 2");
        CreateManifest("999", name: null, installDir: "Broken");
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsPartial);
        Assert.Equal(WarningType.GameScanEntriesSkipped, actual.WarningType);
        Assert.Single(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_NonGameManifest_IgnoresItAndReturnsSuccess()
    {
        // Arrange
        CreateInstalledGame("620", "Portal 2", "Portal 2");
        CreateInstalledGame("1493710", "Proton Experimental", "Proton - Experimental");
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Portal 2", game.Name);
    }

    [Fact]
    public async Task ScanAsync_GameFolderMissing_IgnoresItAndReturnsSuccess()
    {
        // Arrange
        CreateManifest("620", "Portal 2", "Portal 2");
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }


    private HostFolders CreateHostFolders() =>
        new(UserProfile: _root,
            ConfigHome: Path.Combine(_root, ".config"),
            DataHome: Path.Combine(_root, ".local", "share"),
            ProgramData: _root,
            RoamingAppData: _root);

    private SteamScanner CreateScanner() =>
        new(NullLogger<SteamScanner>.Instance, CreateHostFolders(), new EmptyRegistryReader());

    private void CreateManifest(string appId, string? name, string installDir)
    {
        var steamapps = Directory.CreateDirectory(Path.Combine(SteamRoot, "steamapps")).FullName;
        var nameLine = name is null ? "" : $"\"name\"  \"{name}\"";
        File.WriteAllText(Path.Combine(steamapps, $"appmanifest_{appId}.acf"),
            $$"""
              "AppState"
              {
                  "appid"  "{{appId}}"
                  {{nameLine}}
                  "installdir"  "{{installDir}}"
              }
              """);
    }

    private void CreateInstalledGame(string appId, string name, string installDir)
    {
        CreateManifest(appId, name, installDir);
        Directory.CreateDirectory(Path.Combine(SteamRoot, "steamapps", "common", installDir));
    }
}
