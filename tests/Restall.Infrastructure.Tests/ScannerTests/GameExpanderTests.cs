// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.GameScanDTOs;
using Restall.Domain.Entities;
using Restall.Infrastructure.Scanners.Common;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class GameExpanderTests
{
    [Fact]
    public void ExpandCollection_LaunchExecutableHint_IsKeptOnEveryPart()
    {
        // Arrange
        var installFolder = Path.Combine("games", "Mass Effect Legendary Edition");
        var launchHint = Path.Combine(installFolder, "Launcher.exe");
        var game = new ScannedGame("Mass Effect Legendary Edition",
            installFolder,
            Game.Platform.Steam,
            "1328670",
            LaunchExecutableHint: launchHint);
        // Act
        var actual = GameExpander.ExpandCollection(game).ToList();
        // Assert
        Assert.Equal(3, actual.Count);
        Assert.All(actual, part => Assert.Equal(launchHint, part.LaunchExecutableHint));
    }
}
