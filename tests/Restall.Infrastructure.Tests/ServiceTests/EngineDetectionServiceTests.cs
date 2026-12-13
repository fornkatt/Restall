// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Domain.Entities;
using Restall.Infrastructure.Services;

namespace Restall.Infrastructure.Tests.ServiceTests;

public class EngineDetectionServiceTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-engine-").FullName;

    [Fact]
    public void Inspect_UnrealLayout_ReturnsGameWithShippingFolderAndUnreal()
    {
        // Arrange
        CreateFile("Redacted/Binaries/Win64/Redacted-Win64-Shipping.exe");
        var scanned = new ScannedGame("Redacted", _root, Game.Platform.Epic, "123");
        var sut = CreateService();
        // Act
        var actual = sut.Inspect(scanned);
        // Assert
        Assert.NotNull(actual);
        Assert.Equal(Path.Combine(_root, "Redacted", "Binaries", "Win64"), actual.ExecutablePath);
        Assert.Equal(Game.Engine.Unreal, actual.EngineName);
        Assert.Equal("Redacted", actual.Name);
    }

    [Fact]
    public void Inspect_NoGameExe_ReturnsNull()
    {
        // Arrange
        CreateFile("UnityCrashHandler64.exe");
        var scanned = new ScannedGame("Cat Quest", _root, Game.Platform.Epic, "123");
        var sut = CreateService();
        // Act
        var actual = sut.Inspect(scanned);
        // Assert
        Assert.Null(actual);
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
        Assert.NotNull(actual);
        Assert.Equal(hint, actual.ExecutablePath);
        Assert.Equal(_root, actual.InstallFolder);
    }

    [Fact]
    public void Inspect_Xbox_KeepsHintAsPathAndDetectsEngine()
    {
        // Arrange
        CreateFile("Content/Grounded/Binaries/WinGDK/Grounded-WinGDK-Shipping.exe");
        var contentFolder = Path.Combine(_root, "Content");
        var scanned = new ScannedGame("Grounded", _root, Game.Platform.Xbox, "9ABCDEF12345", contentFolder);
        var sut = CreateService();
        // Act
        var actual = sut.Inspect(scanned);
        // Assert
        Assert.NotNull(actual);
        Assert.Equal(contentFolder, actual.ExecutablePath);
        Assert.Equal(Game.Engine.Unreal, actual.EngineName);
    }

    private void CreateFile(string relativePath)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }


    private EngineDetectionService CreateService() => new(NullLogger<EngineDetectionService>.Instance);
    public void Dispose() => Directory.Delete(_root, recursive: true);
}
