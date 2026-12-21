// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.Scanners.Parsers;
using Restall.Infrastructure.Tests.ParserTests.Common;

namespace Restall.Infrastructure.Tests.ParserTests;

public class GOGHeroicInstalledParserTests
{
    [Fact]
    public void InstalledParser_ValidEntry_ReturnsAppName()
    {
        // Arrange
        var json = SharedHeroic.ReadInstalledBlockArray("\"installed\"", """
                                                                      { "appName": "1207659037",
                                                                      "install_path": "C:\\Games\\Heroic\\Alan Wake" }
                                                                      """);
        // Act
        var result = HeroicInstalledParser.InstalledParser(json, Game.Platform.GOG);

        //Assert
        Assert.True(result.IsSuccess, result.Message);
        var actual = Assert.Single(result.Value!);
        Assert.Equal("1207659037", actual.AppName);
    }

    [Fact]
    public void InstalledParser_EntryIsDLC_ReturnsFalse()
    {
        // Arrange
        var json = SharedHeroic.ReadInstalledBlockArray("\"installed\"", """
                                                                      {
                                                                      "install_path": "C:\\Games\\Heroic\\Shadow of the Tomb Raider",
                                                                       "appName": "1356518037", "is_dlc": false }
                                                                      """);
        // Act
        var result = HeroicInstalledParser.InstalledParser(json, Game.Platform.GOG);

        //Assert
        Assert.True(result.IsSuccess, result.Message);
        var actual = Assert.Single(result.Value!);
        Assert.False(actual.IsDlc);
    }

    [Fact]
    public void InstalledParser_MissingAppName_ReturnsEmptyAppName()
    {
        // Arrange
        var json = SharedHeroic.ReadInstalledBlockArray("\"installed\"", """
                                                                      { "install_path": "C:\\Games\\Heroic\\Shadow of the Tomb Raider" }
                                                                      """);

        // Act
        var result = HeroicInstalledParser.InstalledParser(json, Game.Platform.GOG);

        //Assert
        Assert.True(result.IsSuccess, result.Message);
        var actual = Assert.Single(result.Value!);
        Assert.Empty(actual.AppName);
    }

    [Fact]
    public void InstalledParser_MissingInstallPath_ReturnsEmptyInstallPath()
    {
        // Arrange
        var json = SharedHeroic.ReadInstalledBlockArray("\"installed\"", """
                                                                      { "appName": "1356518037", "is_dlc": false }
                                                                      """);
        // Act
        var result = HeroicInstalledParser.InstalledParser(json, Game.Platform.GOG);

        //Assert
        Assert.True(result.IsSuccess, result.Message);
        var actual = Assert.Single(result.Value!);
        Assert.Empty(actual.InstallPath);
    }

    [Fact]
    public void InstalledParser_InvalidJson_ReturnsJsonParseFailure()
    {
        // Arrange
        const string json = "installed.jso";
        // Act
        var result = HeroicInstalledParser.InstalledParser(json, Game.Platform.GOG);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.JsonParseFailure, result.ErrorType);
    }

}
