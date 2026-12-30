// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Application.Stores;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Scanners.Parsers;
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

    [Fact]
    public async Task ScanAsync_AppInfoSaysTool_IgnoresIt()
    {
        // Arrange
        CreateInstalledGame("340", "Half-Life 2: Lost Coast", "Half-Life 2");
        WriteAppInfo(appId: 340, type: 4);
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_AppInfoSaysGame_KeepsItDespiteNonGameName()
    {
        // Arrange
        CreateInstalledGame("999", "Proton Adventure", "Proton Adventure");
        WriteAppInfo(appId: 999, type: 1);
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        var game = Assert.Single(actual.Value);
        Assert.Equal("Proton Adventure", game.Name);
    }


    private HostFolders CreateHostFolders() =>
        new(UserProfile: _root,
            ProgramData: _root,
            RoamingAppData: _root);

    private SteamScanner CreateScanner() =>
        new(NullLogger<SteamScanner>.Instance, CreateHostFolders(), new EmptyRegistryReader(), new GameManifestCatalog());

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

    private void WriteAppInfo(uint appId, uint type)
    {
        var folder = Directory.CreateDirectory(Path.Combine(SteamRoot, "appcache", "appinfo")).FullName;
        var shard = SteamAppInfoParser.GetShardIndex(appId);
        using var writer = new BinaryWriter(File.Create(Path.Combine(folder, $"appinfo_{shard:x2}.vdf")));

        writer.Write(0x0756442Au);    // version 42
        writer.Write(new byte[12]);   // universe, shard index, shard count
        writer.Write(1u);             // app count
        writer.Write(new byte[24]);   // rest of the header
        writer.Write(appId);
        writer.Write(new byte[8]);    // data offset and size
        writer.Write(41u);            // summary size: 37 + 4
        writer.Write(new byte[37]);   // fields before the type
        writer.Write(type);
    }


}
