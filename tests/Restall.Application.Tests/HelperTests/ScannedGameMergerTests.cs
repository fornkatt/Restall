// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;
using Restall.Domain.Entities;

namespace Restall.Application.Tests.HelperTests;

public class ScannedGameMergerTests
{
    [Fact]
    public void Merge_SameFolderTwice_ReturnsOne()
    {
        // Act
        var result = ScannedGameMerger.Merge(
        [
            CreateGame("C:/Games/TestGame"),
            CreateGame("C:/Games/TestGame")
        ]);
        // Assert
        Assert.Single(result);
    }

    [Fact]
    public void Merge_BothGamesHavePlatformId_FirstWins()
    {
        // Act
        var result = ScannedGameMerger.Merge(
        [
            CreateGame("C:/Games/TestGame", "TestOne"),
            CreateGame("C:/Games/TestGame", "TestTwo")
        ]);
        // Assert
        var actual = Assert.Single(result);
        Assert.Equal("TestOne", actual.PlatformId);
    }

    [Fact]
    public void Merge_OneGameHasPlatformId_ThatGameWins()
    {
        // Act
        var result = ScannedGameMerger.Merge(
        [
            CreateGame("C:/Games/TestGame"),
            CreateGame("C:/Games/TestGame", "TestOne")
        ]);

        // Assert
        var actual = Assert.Single(result);
        Assert.Equal("TestOne", actual.PlatformId);
    }

    [Fact]
    public void Merge_DifferentFolders_KeepBothOfThem()
    {
        // Act
        var result = ScannedGameMerger.Merge(
            [CreateGame("C:/Games/Prey (2006)"), CreateGame("C:/Games/Prey (2017)")]);
        // Assert
        Assert.Equal(2, result.Length);
    }

    [Fact]
    public void Merge_SameFolderDifferentExecutableHints_KeepsBoth()
    {
        // Act
        var result = ScannedGameMerger.Merge(
        [
            CreateGame("C:/Games/MassEffect", executableHint: "C:/Games/MassEffect/ME1"),
            CreateGame("C:/Games/MassEffect", executableHint: "C:/Games/MassEffect/ME2")
        ]);
        // Assert
        Assert.Equal(2, result.Length);
    }


    private static ScannedGame CreateGame(string installFolder, string? platformId = null,
        string? executableHint = null, string name = "Game") =>
        new(name, installFolder, Game.Platform.Unknown, platformId, executableHint);

}
