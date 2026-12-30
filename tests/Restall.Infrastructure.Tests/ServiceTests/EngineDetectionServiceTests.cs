// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Stores;
using Restall.Domain.Entities;
using Restall.Infrastructure.Services;

namespace Restall.Infrastructure.Tests.ServiceTests;

public class EngineDetectionServiceTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-engine-").FullName;

    [Fact]
    public void Inspect_UnrealLayout_ReturnsShippingFolderAndUnreal()
    {
        // Arrange
        CreateFile("Redacted/Binaries/Win64/Redacted-Win64-Shipping.exe");
        var scanned = new ScannedGame("Redacted", _root, Game.Platform.Epic, "123");
        var sut = CreateService();
        var expected = Path.Combine(_root, "Redacted", "Binaries", "Win64");
        // Act
        var actual = sut.Inspect(scanned);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(expected, actual.Value!.ExecutablePath);
        Assert.Equal(Game.Engine.Unreal, actual.Value!.Engine);
    }

    [Fact]
    public void Inspect_UnityLayout_ReturnsPlayerFolderAndUnity()
    {
        // Arrange
        CreateFile("Game/Game.exe");
        CreateFile("Game/Game_Data/globalgamemanagers");
        CreateFile("Game/UnityPlayer.dll");
        var scanned = new ScannedGame("Game", _root, Game.Platform.Steam, "1");
        var sut = CreateService();
        var expected = Path.Combine(_root, "Game");

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(expected, actual.Value!.ExecutablePath);
        Assert.Equal(Game.Engine.Unity, actual.Value!.Engine);
    }

    [Fact]
    public void Inspect_UnityLayoutWithoutPlayerDll_ReturnsExeFolderAndUnity()
    {
        // Arrange
        CreateFile("Game.exe");
        CreateFile("Game_Data/mainData");
        var scanned = new ScannedGame("Game", _root, Game.Platform.Steam, "1");
        var sut = CreateService();

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(_root, actual.Value!.ExecutablePath);
        Assert.Equal(Game.Engine.Unity, actual.Value.Engine);
    }


    [Fact]
    public void Inspect_NoGameExe_ReturnsFileNotFound()
    {
        // Arrange
        CreateFile("UnityCrashHandler64.exe");
        var scanned = new ScannedGame("Cat Quest", _root, Game.Platform.Epic, "123");
        var sut = CreateService();
        // Act
        var actual = sut.Inspect(scanned);
        // Assert
        Assert.False(actual.IsSuccess);
        Assert.Equal(ErrorType.FileNotFound, actual.ErrorType);
    }

    [Fact]
    public void Inspect_ExecutableHintSet_SearchesFromHint()
    {
        // Arrange
        CreateFile("Game/ME1/MassEffect1.exe");
        CreateFile("Game/ME2/MassEffect2.exe");
        var hint = Path.Combine(_root, "Game", "ME2");
        var scanned = new ScannedGame("Mass Effect Legendary Edition - ME2", _root, Game.Platform.Steam, "1328670",
            hint);
        var sut = CreateService();

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(hint, actual.Value!.ExecutablePath);
    }

    [Fact]
    public void Inspect_KnownExecutableFolderSet_KeepsFolderAndDetectsEngine()
    {
        // Arrange
        CreateFile("Content/Grounded/Binaries/WinGDK/Grounded-WinGDK-Shipping.exe");
        var contentFolder = Path.Combine(_root, "Content");
        var scanned = new ScannedGame("Grounded", contentFolder, Game.Platform.Xbox, "9ABCDEF12345",
            KnownExecutableFolder: contentFolder);
        var sut = CreateService();
        // Act
        var actual = sut.Inspect(scanned);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(contentFolder, actual.Value!.ExecutablePath);
        Assert.Equal(Game.Engine.Unreal, actual.Value.Engine);
    }

    [Fact]
    public void Inspect_PreferredFolderOnlyHasCrashHandler_UsesRootFolder()
    {
        // Arrange
        CreateFile("bin/crashmsg.exe");
        CreateFile("r5apex.exe");
        var scanned = new ScannedGame("Apex Legends", _root, Game.Platform.Steam, "1172470");
        var sut = CreateService();

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(_root, actual.Value!.ExecutablePath);
    }

    [Fact]
    public void Inspect_ExeAtMaxSearchDepth_ReturnsItsFolder()
    {
        // Arrange
        CreateFile("a/b/c/d/Game.exe");
        var scanned = new ScannedGame("Game", _root, Game.Platform.Steam, "1");
        var sut = CreateService();
        var expected = Path.Combine(_root, "a", "b", "c", "d");

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(expected, actual.Value!.ExecutablePath);
    }

    [Fact]
    public void Inspect_ExeBelowMaxSearchDepth_ReturnsFileNotFound()
    {
        // Arrange
        CreateFile("a/b/c/d/e/Game.exe");
        var scanned = new ScannedGame("Game", _root, Game.Platform.Steam, "1");
        var sut = CreateService();

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.False(actual.IsSuccess);
        Assert.Equal(ErrorType.FileNotFound, actual.ErrorType);
    }

    [Fact]
    public void Inspect_PreferredFolderAndRootHaveExe_ReturnsPreferredFolder()
    {
        // Arrange
        CreateFile("Game.exe");
        CreateFile("bin/Game.exe");
        var scanned = new ScannedGame("Game", _root, Game.Platform.Steam, "1");
        var sut = CreateService();
        var expected = Path.Combine(_root, "bin");

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(expected, actual.Value!.ExecutablePath);
    }

    [Fact]
    public void Inspect_SeveralPreferredFoldersHaveExe_ReturnsFirstPreferredFolder()
    {
        // Arrange
        CreateFile("bin/x64/Game.exe");
        CreateFile("bin/x64_dx12/Game.exe");
        var expected = Path.Combine(_root, "bin", "x64_dx12");
        var scanned = new ScannedGame("Game", _root, Game.Platform.Steam, "1");
        var sut = CreateService();

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.True(actual.IsSuccess);
        Assert.Equal(expected, actual.Value!.ExecutablePath);
    }

    [Fact]
    public void Inspect_InstallFolderMissing_ReturnsDirectoryNotFound()
    {
        // Arrange
        var missing = Path.Combine(_root, "missing");
        var scanned = new ScannedGame("Game", missing, Game.Platform.Steam, "1");
        var sut = CreateService();

        // Act
        var actual = sut.Inspect(scanned);

        // Assert
        Assert.False(actual.IsSuccess);
        Assert.Equal(ErrorType.DirectoryNotFound, actual.ErrorType);
    }

    private EngineDetectionService CreateService() =>
        new(NullLogger<EngineDetectionService>.Instance, new GameManifestCatalog());

    private void CreateFile(string relativePath)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
