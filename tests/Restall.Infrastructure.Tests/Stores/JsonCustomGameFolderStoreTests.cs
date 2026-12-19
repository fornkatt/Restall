// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Infrastructure.Stores;

namespace Restall.Infrastructure.Tests.Stores;

public sealed class JsonCustomGameFolderStoreTests : IDisposable
{
    private const string Filename = "custom-game-folders.json";

    private readonly string _tempDir = Directory.CreateTempSubdirectory("restall-tests-").FullName;
    private readonly string _legacyDir = Directory.CreateTempSubdirectory("restall-tests-legacy-").FullName;
    private string FilePath => Path.Combine(_tempDir, Filename);
    private string LegacyFilePath => Path.Combine(_legacyDir, Filename);

    public void Dispose()
    {
        Directory.Delete(_tempDir, recursive: true);
        Directory.Delete(_legacyDir, recursive: true);
    }

    [Fact]
    public void AddFolder_StoreIsReloaded_ReturnsSavedFolder()
    {
        // Arrange
        var sut = CreateStore(_tempDir);

        // Act
        sut.AddFolder("/Games");
        var reloaded = CreateStore(_tempDir);

        // Assert
        var folder = Assert.Single(reloaded.GetFolders());
        Assert.Equal("/Games", folder);
    }

    [Fact]
    public void AddFolder_SameFolderIsAddedTwice_StoresItOnce()
    {
        // Arrange
        var sut = CreateStore(_tempDir);

        // Act
        sut.AddFolder("/Games");
        sut.AddFolder("/Games");

        // Assert
        Assert.Single(sut.GetFolders());
    }

    [Fact]
    public void GetFolders_FileIsCorrupt_ReturnsNoFolders()
    {
        // Arrange
        File.WriteAllText(FilePath, "this is not json");

        // Act
        var sut = CreateStore(_tempDir);

        // Assert
        Assert.Empty(sut.GetFolders());
    }

    [Fact]
    public void AddFolder_DirectoryDoesNotExist_CreatesFile()
    {
        // Arrange
        var settingsDirectory = Path.Combine(_tempDir, "NewFolder");
        var sut = CreateStore(settingsDirectory);

        // Act
        sut.AddFolder("/Games");

        // Assert
        Assert.True(File.Exists(Path.Combine(settingsDirectory, Filename)));
    }

    [Fact]
    public void GetFolders_LegacyFileWasCopiedOnEarlierStart_ReturnsCopiedFolders()
    {
        // Arrange
        File.WriteAllText(LegacyFilePath, """["/Games"]""");
        CreateStore(_tempDir);
        File.Delete(LegacyFilePath);

        // Act
        var sut = CreateStore(_tempDir);

        // Assert
        var folder = Assert.Single(sut.GetFolders());
        Assert.Equal("/Games", folder);
    }

    [Fact]
    public void GetFolders_FileExistsInBothDirectories_ReturnsSettingsFolders()
    {
        // Arrange
        File.WriteAllText(FilePath, """["/Games"]""");
        File.WriteAllText(LegacyFilePath, """["/OldGames"]""");

        // Act
        var sut = CreateStore(_tempDir);

        // Assert
        var folder = Assert.Single(sut.GetFolders());
        Assert.Equal("/Games", folder);
    }

    private JsonCustomGameFolderStore CreateStore(string settingsDirectory) =>
        new(NullLogger<JsonCustomGameFolderStore>.Instance, settingsDirectory, _legacyDir);
}
