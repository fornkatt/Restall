// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.Services;
using Restall.Application.Stores;
using Restall.Application.Tests.Fakes;
using Restall.Application.Texts;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;

namespace Restall.Application.Tests.ServiceTests;

public class GameEntryAssemblerTests
{
    [Fact]
    public void Assemble_GameWithReShadeAndListedMod_ReturnsEntryFromCatalogAndReShadeUpdate()
    {
        var catalog = CreateCatalogWithListedTestGame();
        var reShadeUpdate = new UpdateAvailability(true, "6.4.1");
        var updateCheckService = new FakeUpdateCheckService();
        updateCheckService.ReturnForReShade(reShadeUpdate);
        var sut = CreateAssembler(catalog, updateCheckService);
        var game = CreateGame();
        game.ReShade = new ReShade { Arch = Architecture.X32 };

        var actual = sut.Assemble(game);

        Assert.Same(game, actual.Game);
        Assert.Equal(Architecture.X32, actual.RecommendedArchitecture);
        Assert.Equal(RenoDXTexts.GetListedAsText("Test Game"), actual.RenoDXEntry.HeadingText);
        Assert.Same(reShadeUpdate, actual.ReShadeUpdate);
    }

    [Fact]
    public void Assemble_GameWithoutReShade_ReturnsNoReShadeUpdate()
    {
        var updateCheckService = new FakeUpdateCheckService();
        updateCheckService.ReturnForReShade(new UpdateAvailability(true, "6.4.1"));
        var sut = CreateAssembler(new RenoDXCatalog(), updateCheckService);
        var game = CreateGame();

        var actual = sut.Assemble(game);

        Assert.Null(actual.ReShadeUpdate);
    }

    [Fact]
    public void Assemble_ListedGameWithoutReShadeAndRenoDXInstalled_ReturnsReShadeNotFoundNotice()
    {
        var sut = CreateAssembler(CreateCatalogWithListedTestGame(), new FakeUpdateCheckService());
        var renoDX = new RenoDX { Arch = Architecture.X64, OriginalName = "renodx-game.addon64" };
        var game = CreateGame();
        game.RenoDX = renoDX;

        var actual = sut.Assemble(game);

        Assert.Contains(RenoDXTexts.GetNoticeText(RenoDXAvailability.Notice.ReShadeNotFoundInGameFolder),
            actual.RenoDXEntry.Notices);
    }

    [Fact]
    public void Assemble_GameWithoutBitnessEvidence_ReturnsX64AsRecommendedArchitecture()
    {
        var sut = CreateAssembler(new RenoDXCatalog(), new FakeUpdateCheckService());
        var game = CreateGame();

        var actual = sut.Assemble(game);

        Assert.Equal(Architecture.X64, actual.RecommendedArchitecture);
    }

    [Fact]
    public void Assemble_GameModWithBothFilesAndReShadeInstalled_ReturnsEntryWithoutArchitecturePick()
    {
        var sut = CreateAssembler(CreateCatalogWithTwoBuildTestGame(), new FakeUpdateCheckService());
        var game = CreateGame();
        game.ReShade = new ReShade { Arch = Architecture.X64 };

        var actual = sut.Assemble(game);

        Assert.False(actual.RenoDXEntry.CanPickArchitecture);
    }

    [Fact]
    public void Assemble_ReShadeInstalledAsVersionDllAndD3D9Detected_ReturnsVersionDllAsRecommendedFilename()
    {
        var sut = CreateAssembler(new RenoDXCatalog(), new FakeUpdateCheckService());
        var game = CreateGame();
        game.ReShade = new ReShade { SelectedFilename = "version.dll", Arch = Architecture.X64 };
        game.DetectedGraphicsApiFamily = GraphicsApiFamily.D3D9;

        var actual = sut.Assemble(game);

        Assert.Equal("version.dll",
            actual.ReShadeFilenameRecommendation.Option.GetFilename(actual.RecommendedArchitecture));
    }

    [Fact]
    public void Assemble_GameMayUseD3D9_ReturnsDxgiDllAsRecommendedFilename()
    {
        var sut = CreateAssembler(new RenoDXCatalog(), new FakeUpdateCheckService());
        var game = CreateGame();
        game.MayUseD3D9 = true;

        var actual = sut.Assemble(game);

        Assert.Equal("dxgi.dll",
            actual.ReShadeFilenameRecommendation.Option.GetFilename(actual.RecommendedArchitecture));
    }

    [Fact]
    public void Assemble_ReShadeInstalledAsVersionDll_ReturnsVersionDllAsFirstAdvancedOption()
    {
        var sut = CreateAssembler(new RenoDXCatalog(), new FakeUpdateCheckService());
        var game = CreateGame();
        game.ReShade = new ReShade { SelectedFilename = "version.dll", Arch = Architecture.X64 };

        var actual = sut.Assemble(game);

        Assert.Equal("version.dll", actual.ReShadeFilenameRecommendation.AdvancedOptions[0].Filename64Bit);
    }

    private static RenoDXCatalog CreateCatalogWithListedTestGame()
    {
        var catalog = new RenoDXCatalog();
        catalog.LoadModDatabase(new RenoDXModDatabase(
        [
            new RenoDXGameMod("Test Game", RenoDXModStatus.Done, null, null, null, null, null, null, null)
        ], [], []));

        return catalog;
    }

    private static RenoDXCatalog CreateCatalogWithTwoBuildTestGame()
    {
        var catalog = new RenoDXCatalog();

        catalog.LoadModDatabase(new RenoDXModDatabase(
        [
            new RenoDXGameMod("Test Game", RenoDXModStatus.Done, null,
                "https://restalltests.com/renodx-game.addon64", "https://restalltests.com/renodx-game.addon32",
                null, null, null, null)
        ], [], []));

        return catalog;
    }

    private static Game CreateGame() => new()
    {
        Name = "Test Game",
        InstallFolder = "TestGame",
        ExecutablePath = "TestGame"
    };

    private static GameEntryAssembler
        CreateAssembler(RenoDXCatalog catalog, FakeUpdateCheckService updateCheckService) =>
        new(NullLogger<GameEntryAssembler>.Instance, catalog, updateCheckService);
}
