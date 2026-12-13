// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later


using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Services;
using Restall.Application.Tests.Fakes;
using Restall.Domain.Entities;

namespace Restall.Application.Tests.ServiceTests;

public class GameScannerOrchestratorTests
{
    private readonly FakeGameScanner _steam = new(GameSource.Steam);
    private readonly FakeGameScanner _heroic = new(GameSource.Heroic);
    private readonly FakeGameScanner _gogGalaxy = new(GameSource.GOGGalaxy);
    private readonly FakeGameScanProgress _progress = new();

    [Fact]
    public async Task ScanAsync_SourceNotFound_DoesNotScanIt()
    {
        // Arrange
        _steam.ReturnNotFound();
        _heroic.ReturnGames();
        var sut = CreateOrchestrator(_steam, _heroic);
        // Act
        await sut.ScanAsync(_progress);
        // Assert
        Assert.Equal(0, _steam.ScanCallCount);
    }

    [Fact]
    public async Task ScanAsync_SourceAccessDenied_ReportsDeniedWithoutScanning()
    {
        // Arrange
        _steam.ReturnGames();
        _heroic.ReturnAccessDenied("/home/user/.config/heroic");
        var sut = CreateOrchestrator(_steam, _heroic);
        // Act
        var actual = await sut.ScanAsync(_progress);
        // Assert
        var denied = Assert.Single(actual.DeniedSources);
        Assert.Equal(GameSource.Heroic, denied.Source);
        Assert.Equal("/home/user/.config/heroic", denied.Path);
        Assert.Equal(0, _heroic.ScanCallCount);
    }

    [Fact]
    public async Task ScanAsync_ScanFails_ReportsFailedSource()
    {
        // Arrange
        _steam.ReturnGames();
        _heroic.ReturnScanFailure(ErrorType.JsonParseFailure);
        var sut = CreateOrchestrator(_steam, _heroic);
        // Act
        var actual = await sut.ScanAsync(_progress);
        // Assert
        var failed = Assert.Single(actual.FailedSources);
        Assert.Equal(GameSource.Heroic, failed.Source);
        Assert.Equal(ErrorType.JsonParseFailure, failed.ErrorType);
    }

    [Fact]
    public async Task ScanAsync_ScanPartial_KeepsGamesAndReportsIncompleteSource()
    {
        // Arrange
        _steam.ReturnGames();
        _heroic.ReturnPartial(WarningType.GameScanEntriesSkipped, CreateGame("C:/Games/Cronos"));
        var sut = CreateOrchestrator(_steam, _heroic);
        // Act
        var actual = await sut.ScanAsync(_progress);
        // Assert
        var incomplete = Assert.Single(actual.IncompleteSources);
        Assert.Single(actual.Games);
        Assert.Equal(GameSource.Heroic, incomplete.Source);
        Assert.Equal(WarningType.GameScanEntriesSkipped, incomplete.WarningType);
    }

    [Fact]
    public async Task ScanAsync_SomeSourcesNotFound_ProgressCountsFoundSourcesOnly()
    {
        // Arrange
        _steam.ReturnNotFound();
        _heroic.ReturnGames();
        var sut = CreateOrchestrator(_steam, _heroic);
        // Act
        await sut.ScanAsync(_progress);
        // Assert
        var report = Assert.Single(_progress.Reports);
        Assert.Equal(1, report.ScannersCompleted);
        Assert.Equal(1, report.TotalScanners);
    }

    [Fact]
    public async Task ScanAsync_TwoSourcesFindSameFolder_ReturnsOneGame()
    {
        // Arrange
        _gogGalaxy.ReturnGames(CreateGame("C:/Games/Cronos"));
        _heroic.ReturnGames(CreateGame("C:/Games/Cronos"));
        var sut = CreateOrchestrator(_gogGalaxy, _heroic);
        // Act
        var actual = await sut.ScanAsync(_progress);
        // Assert
        Assert.Single(actual.Games);
    }

    private GameScannerOrchestrator CreateOrchestrator(params FakeGameScanner[] scanners) =>
        new(scanners, NullLogger<GameScannerOrchestrator>.Instance);

    private static ScannedGame CreateGame(string installFolder) =>
        new("Game", installFolder, Game.Platform.Unknown, null);
}
