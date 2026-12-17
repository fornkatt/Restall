// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Tests.HeroicTests.Common;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class HeroicScannerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;
    private string HeroicRoot => Path.Combine(_root, "AppData", "Roaming", "heroic");
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void CheckAvailability_NoHeroicFolder_ReturnsNotFound()
    {
        // Arrange
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.NotFound, actual.Presence);
    }

    [Fact]
    public void CheckAvailability_HeroicFolderExists_ReturnsFound()
    {
        // Arrange
        Directory.CreateDirectory(HeroicRoot);
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.Found, actual.Presence);
    }

    [Fact]
    public async Task ScanAsync_EpicGame_ReturnsGameWithLibraryTitle()
    {
        // Arrange

        var installPath = CreateGameFolder("AlanWake2");
        WriteEpicInstalled(SharedHeroic.EpicInstalledEntry("AlanWake2App", Escape(installPath)));
        WriteEpicLibrary(SharedHeroic.LibraryEntry("AlanWake2App", "Alan Wake 2"));

        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Alan Wake 2", game.Name);
        Assert.Equal(Game.Platform.Epic, game.Platform);
        Assert.Equal(installPath, game.InstallFolder);
    }

    [Fact]
    public async Task ScanAsync_DlcEntry_IgnoresItAndReturnsSuccess()
    {
        // Arrange
        var installPath = CreateGameFolder("FalloutNewVegas");

        WriteEpicInstalled(SharedHeroic.EpicInstalledEntry("FNV", Escape(installPath)),
            SharedHeroic.EpicInstalledEntry("FNVDlc", Escape(installPath), isDlc: true));

        WriteEpicLibrary(
            SharedHeroic.LibraryEntry("FNV", "Fallout: New Vegas"));

        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(actual.IsPartial);
        Assert.Single(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_GOGGame_ReturnsGameWithLibraryTitle()
    {
        // Arrange
        var installPath = CreateGameFolder("Cronos");
        WriteGOGInstalled(SharedHeroic.GOGInstalledEntry("1234567890", Escape(installPath)));
        WriteGOGLibrary(SharedHeroic.LibraryEntry("1234567890", "Cronos: The New Dawn"));

        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Cronos: The New Dawn", game.Name);
        Assert.Equal(Game.Platform.GOG, game.Platform);
        Assert.Equal(installPath, game.InstallFolder);
    }

    [Fact]
    public async Task ScanAsync_EntryNotInLibrary_ReturnsPartial()
    {
        // Arrange
        var alanWake = CreateGameFolder("AlanWake2");
        var unknownGame = CreateGameFolder("Unknown");

        WriteEpicInstalled(
            SharedHeroic.EpicInstalledEntry("AlanWake2App", Escape(alanWake)),
            SharedHeroic.EpicInstalledEntry("UnknownApp", Escape(unknownGame)));

        WriteEpicLibrary(
            SharedHeroic.LibraryEntry("AlanWake2App", "Alan Wake 2"));

        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(actual.IsPartial);
        Assert.Equal(WarningType.GameScanEntriesSkipped, actual.WarningType);
        Assert.Single(actual.Value);
    }


    private HeroicScanner CreateScanner() =>
        new(NullLogger<HeroicScanner>.Instance, CreateHostFolders());

    private HostFolders CreateHostFolders() =>
        new(UserProfile: _root,
            ConfigHome: Path.Combine(_root, ".config"),
            DataHome: Path.Combine(_root, ".local", "share"),
            ProgramData: _root,
            RoamingAppData: Path.Combine(_root, "AppData", "Roaming"));

    private string CreateGameFolder(string name) =>
        Directory.CreateDirectory(Path.Combine(_root, "Games", name)).FullName;

    private void WriteHeroicFile(string json, params string[] relativePath)
    {
        var path = Path.Combine([HeroicRoot, .. relativePath]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    private static string Escape(string path) => path.Replace(@"\", @"\\");
    private void WriteEpicInstalled(params string[] entries) =>
        WriteHeroicFile(SharedHeroic.ReadHeroicBlock(entries),
            "legendaryConfig", "legendary", "installed.json");

    private void WriteEpicLibrary(params string[] entries) =>
        WriteHeroicFile(SharedHeroic.ReadInstalledBlockArray("\"library\"", entries),
            "store_cache", "legendary_library.json");

    private void WriteGOGInstalled(params string[] entries) =>
        WriteHeroicFile(SharedHeroic.ReadInstalledBlockArray("\"installed\"", entries),
            "gog_store", "installed.json");

    private void WriteGOGLibrary(params string[] entries) =>
        WriteHeroicFile(SharedHeroic.ReadInstalledBlockArray("\"games\"", entries),
            "store_cache", "gog_library.json");
}
