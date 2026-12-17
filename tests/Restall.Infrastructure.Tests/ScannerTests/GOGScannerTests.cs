// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Tests.Fakes;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class GOGScannerTests : IDisposable
{
    private const string GamesKeyPath = @"SOFTWARE\GOG.com\Games";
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
        _registryReader.ReturnLocalMachineKey(GamesKeyPath, CreateGamesKey());
        var sut = CreateScanner();
        // Act
        var actual = sut.CheckAvailability();
        // Assert
        Assert.Equal(SourcePresence.Found, actual.Presence);
    }

    [Fact]
    public async Task ScanAsync_ValidGame_ReturnsGame()
    {
        // Arrange
        var installPath = CreateGameFolder("Roki");
        _registryReader.ReturnLocalMachineKey(GamesKeyPath,
            CreateGamesKey(CreateGameKey("1656650384", "Röki", installPath)));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Röki", game.Name);
        Assert.Equal(installPath, game.InstallFolder);
        Assert.Equal(Game.Platform.GOG, game.Platform);
        Assert.Equal("1656650384", game.PlatformId);
    }

    [Fact]
    public async Task ScanAsync_GameFolderMissing_IgnoresGame()
    {
        // Arrange
        var missingPath = Path.Combine(_root, "Games", "Missing");
        _registryReader.ReturnLocalMachineKey(GamesKeyPath,
            CreateGamesKey(CreateGameKey("1656650384", "Röki", missingPath)));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_RegistryError_ReturnsError()
    {
        // Arrange
        _registryReader.ReturnLocalMachineError(GamesKeyPath, ErrorType.RegistryReadFailure);
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsSuccess);
        Assert.Equal(ErrorType.RegistryReadFailure, actual.ErrorType);
    }

    [Fact]
    public async Task ScanAsync_GameWithoutName_ReturnsPartialWithOtherGames()
    {
        // Arrange
        var roki = CreateGameFolder("Roki");
        var unnamed = CreateGameFolder("Unnamed");
        _registryReader.ReturnLocalMachineKey(GamesKeyPath, CreateGamesKey(
            CreateGameKey("1656650384", "Röki", roki),
            CreateGameKey("1111111111", "", unnamed)));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsPartial);
        Assert.Equal(WarningType.GameScanEntriesSkipped, actual.WarningType);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Röki", game.Name);
    }
    [Fact]
    public async Task ScanAsync_DlcEntry_IgnoresIt()
    {
        // Arrange
        var installPath = CreateGameFolder("Witcher3");
        _registryReader.ReturnLocalMachineKey(GamesKeyPath, CreateGamesKey(
            CreateGameKey("1207664663", "The Witcher 3", installPath),
            CreateGameKey("1640424747", "Blood and Wine", installPath, dependsOn: "1207664663")));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("The Witcher 3", game.Name);
    }


    private GOGScanner CreateScanner() =>
        new(NullLogger<GOGScanner>.Instance, _registryReader);

    private string CreateGameFolder(string name) =>
        Directory.CreateDirectory(Path.Combine(_root, "Games", name)).FullName;

    private static RegistryKeySnapshot CreateGamesKey(params RegistryKeySnapshot[] games) =>
        new("Games", new Dictionary<string, string>(), games);

    private static RegistryKeySnapshot CreateGameKey(string id, string name, string path, string dependsOn = "") =>
        new(id,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["gameName"] = name,
                ["path"] = path,
                ["dependsOn"] = dependsOn
            }, []);
}
