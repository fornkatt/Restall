// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Tests.Fakes;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class EAScannerTests : IDisposable
{
    private const string EADesktopKeyPath = @"SOFTWARE\WOW6432Node\Electronic Arts\EA Desktop";
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests-").FullName;
    private readonly FakeRegistryReader _registryReader = new();
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void CheckAvailability_EADesktopFolderMissing_ReturnsNotFound()
    {
        // Arrange
        _registryReader.ReturnLocalMachineKey(EADesktopKeyPath,
            new RegistryKeySnapshot("EA Desktop",
                new Dictionary<string, string> { ["InstallLocation"] = Path.Combine(_root, "Missing") }, []));
        var sut = CreateScanner();

        // Act
        var actual = sut.CheckAvailability();

        // Assert
        Assert.Equal(SourcePresence.NotFound, actual.Presence);
    }

    [Fact]
    public async Task ScanAsync_GamesInBothRegistryViews_ReturnsBoth()
    {
        // Arrange
        var sims = CreateGameFolder("The Sims 4");
        var apex = CreateGameFolder("Apex");
        _registryReader.ReturnLocalMachineKey(@"SOFTWARE\Maxis",
            CreateGamesKey(CreateGameKey("The Sims 4", "The Sims 4", sims)));
        _registryReader.ReturnLocalMachineKey(@"SOFTWARE\WOW6432Node\Respawn",
            CreateGamesKey(CreateGameKey("Apex", "Apex Legends", apex)));
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(actual.IsSuccess, actual.Message);
        Assert.False(actual.IsPartial);
        Assert.Equal(2, actual.Value.Length);
        Assert.Contains(actual.Value, g => g.Name == "The Sims 4");
        Assert.Contains(actual.Value, g => g.Name == "Apex Legends");
    }

    [Fact]
    public async Task ScanAsync_EntryWithoutInstallDir_IgnoresIt()
    {
        // Arrange
        var apex = CreateGameFolder("Apex");
        var emptyEntry = new RegistryKeySnapshot("Empty Entry", new Dictionary<string, string>(), []);
        _registryReader.ReturnLocalMachineKey(@"SOFTWARE\Respawn",
            CreateGamesKey(CreateGameKey("Apex", "Apex Legends", apex), emptyEntry));
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(actual.IsSuccess, actual.Message);
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Apex Legends", game.Name);
    }

    [Fact]
    public async Task ScanAsync_OnePublisherFails_ReturnsPartialWithOtherGames()
    {
        // Arrange
        var apex = CreateGameFolder("Apex");
        _registryReader.ReturnLocalMachineError(@"SOFTWARE\Maxis", ErrorType.PermissionDenied);
        _registryReader.ReturnLocalMachineKey(@"SOFTWARE\Respawn",
            CreateGamesKey(CreateGameKey("Apex", "Apex Legends", apex)));
        var sut = CreateScanner();

        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(actual.IsPartial);
        Assert.Equal(WarningType.GameScanEntriesSkipped, actual.WarningType);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Apex Legends", game.Name);
    }

    private EAScanner CreateScanner() => new(NullLogger<EAScanner>.Instance, _registryReader);
    private string CreateGameFolder(string name) =>
        Directory.CreateDirectory(Path.Combine(_root, "Games", name)).FullName;
    private static RegistryKeySnapshot CreateGameKey(string subKey, string displayName, string installDir) =>
        new(subKey,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["DisplayName"] = displayName,
                ["Install Dir"] = installDir
            }, []);
    private static RegistryKeySnapshot CreateGamesKey(params RegistryKeySnapshot[] games) =>
        new("Games", new Dictionary<string, string>(), games);
}
