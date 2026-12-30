// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.Helpers;
using Restall.Application.Services;
using Restall.Application.Stores;
using Restall.Application.Tests.Fakes;
using Restall.Application.Texts;
using Restall.Application.UseCases;
using Restall.Domain.Common;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;

namespace Restall.Application.Tests.UseCaseTests;

public class FullLibraryRefreshUseCaseTests
{
    private readonly FakeGameScanner _testScanner = new(GameSource.Steam);
    private readonly FakeGameManifestSourceService _gameManifestSourceService = new();
    private readonly FakeEngineDetectionService _engineDetectionService = new();
    private readonly FakeGameNativeBinaryReader _gameNativeBinaryReader = new();
    private readonly FakeParseService _parseService = new();
    private readonly FakeRenoDXModSourceService _renoDXModSourceService = new();
    private readonly RenoDXCatalog _renoDXCatalog = new();

    private static readonly RenoDXTagInfo s_snapshot = new(new DateOnly(2026, 10, 10),
        new Uri("https://restalltests.com/snapshot/"), ["renodx-game.addon64"], []);

    private static readonly RenoDXGameMod s_testGameMod =
        new("Test Game", RenoDXModStatus.Done, null, null, null, null,
            null, null, null);

    private static readonly RenoDXUnrealGenericMod s_unrealGenericMod =
        new("Unreal Generic Mod", RenoDXModStatus.Done, RenoDXUnrealGenericMod.UnrealModMethod.Native,
            null, null);

    private static readonly RenoDXUnityGenericMod s_unityGenericMod =
        new("Unity Generic Mod", RenoDXModStatus.Done, null, null);

    private static readonly GraphicsLibrary s_d3d9Library = new("d3d9.dll", GraphicsApiFamily.D3D9);

    private static readonly GraphicsLibrary s_d3d11Library = new("d3d11.dll", GraphicsApiFamily.Dxgi);

    private static readonly GraphicsLibrary s_d3d12Library = new("d3d12.dll", GraphicsApiFamily.Dxgi);

    private static readonly GraphicsLibrary s_vulkanLibrary = new("vulkan-1.dll", GraphicsApiFamily.Vulkan);

    [Fact]
    public async Task ExecuteAsync_AllFetchesSucceed_ReturnsEntryBuiltFromFetchedModList()
    {
        ArrangeSuccessfulRefresh();
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();
        var entry = Assert.Single(actual.GameEntries);

        Assert.True(actual.IsSuccess);
        Assert.Empty(actual.Warnings);
        Assert.Null(actual.ErrorMessage);
        Assert.Equal("Test Game", entry.Game.Name);
        Assert.Equal(RenoDXTexts.GetListedAsText("Test Game"), entry.RenoDXEntry.HeadingText);
    }

    [Fact]
    public async Task ExecuteAsync_SnapshotFetchFails_ReturnsRefreshWarningAndKeepsLastLoadedSnapshot()
    {
        ArrangeSuccessfulRefresh();
        var lastLoadedSnapshot = new RenoDXTagInfo(new DateOnly(2026, 10, 1),
            new Uri("https://restalltests.com/old-snapshot/"), [], []);
        _renoDXCatalog.LoadSnapshot(lastLoadedSnapshot);
        _parseService.ReturnSnapshotFailure();
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        Assert.True(actual.IsSuccess);
        Assert.Equal("Couldn't refresh the RenoDX Snapshot release. Try refreshing again later.",
            Assert.Single(actual.Warnings));
        Assert.Same(lastLoadedSnapshot, _renoDXCatalog.Snapshot);
    }

    [Fact]
    public async Task ExecuteAsync_SnapshotWithoutFileList_ReturnsFileListWarningAndLoadsSnapshot()
    {
        ArrangeSuccessfulRefresh();
        var snapshotWithoutFileList = new RenoDXTagInfo(new DateOnly(2026, 10, 1),
            new Uri("https://restalltests.com/snapshot/"), [], []);
        _parseService.ReturnPartialSnapshot(snapshotWithoutFileList, WarningType.RenoDXSnapshotFileListUnavailable);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        Assert.Equal("Couldn't read the file list of the RenoDX Snapshot release, so it can't confirm which mods it " +
                     "contains.", Assert.Single(actual.Warnings));
        Assert.Same(snapshotWithoutFileList, _renoDXCatalog.Snapshot);
    }

    [Fact]
    public async Task ExecuteAsync_GameModsFetchFails_ReturnsRefreshWarningAndKeepsLastLoadedGameMods()
    {
        ArrangeSuccessfulRefresh();
        var lastLoadedGameMod = s_testGameMod with { Author = "Earlier Author" };
        var lastLoadedUnrealGenericMod = s_unrealGenericMod with { Name = "Earlier Unreal Generic Mod" };
        _renoDXCatalog.LoadModDatabase(new RenoDXModDatabase([lastLoadedGameMod], [lastLoadedUnrealGenericMod],
            [s_unityGenericMod]));
        _renoDXModSourceService.ReturnGameModsFailure();
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        Assert.Equal("Couldn't refresh the RenoDX mod list. Try refreshing again later.",
            Assert.Single(actual.Warnings));
        Assert.Equal(lastLoadedGameMod, Assert.Single(_renoDXCatalog.ModDatabase.GameMods));
        Assert.Equal(s_unrealGenericMod, Assert.Single(_renoDXCatalog.ModDatabase.UnrealGenericMods));
    }

    [Fact]
    public async Task ExecuteAsync_GameScanFails_ReturnsScanErrorMessageAndStillLoadsSnapshot()
    {
        ArrangeSuccessfulRefresh();
        _testScanner.ReturnScanFailure(ErrorType.FileSystemError);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        Assert.False(actual.IsSuccess);
        Assert.Null(actual.ErrorMessage);
        Assert.Same(s_snapshot, _renoDXCatalog.Snapshot);
    }

    [Fact]
    public async Task ExecuteAsync_GameExeIs32BitNextTo64BitToolAndModHasOnly64BitFile_ReturnsEntryRecommending32Bit()
    {
        ArrangeSuccessfulRefresh();
        _renoDXModSourceService.ReturnGameMods(
            [s_testGameMod with { SnapshotUrl = "https://restalltests.com/renodx-testgame.addon64" }]);
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X32, [s_d3d11Library], []),
            new GameExecutable("padconfig.exe", Architecture.X64, [], []));
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();
        var entry = Assert.Single(actual.GameEntries);

        Assert.Equal(Architecture.X32, entry.RecommendedArchitecture);
    }

    [Fact]
    public async Task ExecuteAsync_GameShips32BitAnd64BitExeAndModHasOnly32BitFile_ReturnsEntryRecommending32Bit()
    {
        ArrangeSuccessfulRefresh();
        _renoDXModSourceService.ReturnGameMods(
            [s_testGameMod with { SnapshotUrl32 = "https://restalltests.com/renodx-testgame.addon32" }]);
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X64, [s_d3d11Library], []),
            new GameExecutable("TestGame32.exe", Architecture.X32, [s_d3d11Library], []));
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();
        var entry = Assert.Single(actual.GameEntries);

        Assert.Equal(Architecture.X32, entry.RecommendedArchitecture);
    }

    [Fact]
    public async Task ExecuteAsync_NoExecutableFound_ReturnsNoGameEntries()
    {
        ArrangeSuccessfulRefresh();
        _engineDetectionService.ReturnNoExecutable();
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        Assert.Empty(actual.GameEntries);
        Assert.True(actual.IsSuccess);
    }


    [Fact]
    public async Task ExecuteAsync_OnlyGameExeImportsD3D9AndNothingNewer_ReturnsD3D9AsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X32, [s_d3d9Library], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFile(s_d3d9Library);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Equal(GraphicsApiFamily.D3D9, entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_D3D9ExeNamesD3D12InFile_ReturnsNothingAsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X64, [s_d3d9Library], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFile(s_d3d9Library, s_d3d12Library);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Null(entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_D3D9ExeFileCannotBeRead_ReturnsNothingAsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X32, [s_d3d9Library], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFileFailure();
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Null(entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_D3D9ExeBesideExeWithoutGraphicsImport_ReturnsNothingAsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X64, [s_d3d9Library], []),
            new GameExecutable("PlayTestGame.exe", Architecture.X64, [], []));
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Null(entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_ExesImportNoDirectXAnd32BitDllImportsD3D9_ReturnsD3D9AsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X32, [], []));
        _gameNativeBinaryReader.ReturnGameDlls(
            new GameDll("Renderer.dll", Architecture.X32, [s_d3d9Library], []),
            new GameDll("VulkanRenderer.dll", Architecture.X32, [s_vulkanLibrary], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFile(s_d3d9Library);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Equal(GraphicsApiFamily.D3D9, entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_D3D9DllBesideDllImportingD3D11_ReturnsNothingAsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X32, [], []));
        _gameNativeBinaryReader.ReturnGameDlls(
            new GameDll("RendererD3D9.dll", Architecture.X32, [s_d3d9Library], []),
            new GameDll("RendererD3D11.dll", Architecture.X32, [s_d3d11Library], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFile(s_d3d9Library);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Null(entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_64BitDllImportsOnlyD3D9_ReturnsNothingAsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutables(
            new GameExecutable("TestGame.exe", Architecture.X64, [], []));
        _gameNativeBinaryReader.ReturnGameDlls(
            new GameDll("Middleware.dll", Architecture.X64, [s_d3d9Library], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFile(s_d3d9Library);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Null(entry.Game.DetectedGraphicsApiFamily);
    }

    [Fact]
    public async Task ExecuteAsync_GameExesCannotBeReadBesideD3D9Dll_ReturnsNothingAsDetectedGraphicsApiFamily()
    {
        ArrangeSuccessfulRefresh();
        _gameNativeBinaryReader.ReturnGameExecutablesFailure();
        _gameNativeBinaryReader.ReturnGameDlls(
            new GameDll("Renderer.dll", Architecture.X32, [s_d3d9Library], []));
        _gameNativeBinaryReader.ReturnGraphicsLibrariesNamedInFile(s_d3d9Library);
        var sut = CreateUseCase();

        var actual = await sut.ExecuteAsync();

        var entry = Assert.Single(actual.GameEntries);
        Assert.Null(entry.Game.DetectedGraphicsApiFamily);
    }

    private void ArrangeSuccessfulRefresh()
    {
        _gameManifestSourceService.ReturnNonGameRules(NonGameFilter.Default);
        _gameManifestSourceService.ReturnNonGameExecutableRules(GameExecutableFilter.Default);
        _gameManifestSourceService.ReturnPreferredExeFolderRules(PreferredExeFolders.Default);
        _testScanner.ReturnGames(new ScannedGame("Test Game", Path.Combine("games", "Test Game"), Game.Platform.Steam,
            "1"));
        _parseService.ReturnReShadeVersions(["6.5.0"]);
        _parseService.ReturnSnapshot(s_snapshot);
        _parseService.ReturnNightlies([]);
        _renoDXModSourceService.ReturnGameMods([s_testGameMod]);
        _renoDXModSourceService.ReturnUnrealGenericMods([s_unrealGenericMod]);
        _renoDXModSourceService.ReturnUnityGenericMods([s_unityGenericMod]);
    }

    private FullLibraryRefreshUseCase CreateUseCase() =>
        new(NullLogger<FullLibraryRefreshUseCase>.Instance,
            _engineDetectionService,
            new FakeGameArtworkService(),
            new FakeModDetectionService(),
            new FakeVersionCatalog(),
            _parseService,
            _renoDXModSourceService,
            new RenoDXModDatabaseBuilder(NullLogger<RenoDXModDatabaseBuilder>.Instance),
            _renoDXCatalog,
            new GameScannerOrchestrator([_testScanner], NullLogger<GameScannerOrchestrator>.Instance),
            new GameEntryAssembler(NullLogger<GameEntryAssembler>.Instance, _renoDXCatalog,
                new FakeUpdateCheckService()),
            new GameNativeBinaryInspector(_gameNativeBinaryReader, new GameManifestCatalog()),
            new GameManifestLoader(_gameManifestSourceService,
                new GameManifestCatalog()));
}
