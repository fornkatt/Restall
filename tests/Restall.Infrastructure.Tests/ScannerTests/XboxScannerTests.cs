// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging.Abstractions;
using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Tests.Fakes;

namespace Restall.Infrastructure.Tests.ScannerTests;

public class XboxScannerTests : IDisposable
{
    private const string PackagesKeyPath = @"SOFTWARE\Microsoft\GamingServices\PackageRepository\Root";

    private const string GroundedConfig =
        """
        <Game configVersion="1">
          <StoreId>9PJTHRNVH62H</StoreId>
          <ShellVisuals DefaultDisplayName="Grounded" />
        </Game>
        """;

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
    public async Task ScanAsync_ValidPackage_ReturnsGame()
    {
        // Arrange
        var gameFolder = CreateGameFolder("Grounded", GroundedConfig);
        AddPackages(CreatePackageKey("Grounded", gameFolder));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.False(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Grounded", game.Name);
        Assert.Equal(gameFolder, game.InstallFolder);
        Assert.Equal(Game.Platform.Xbox, game.Platform);
        Assert.Equal("9PJTHRNVH62H", game.PlatformId);
    }

    [Fact]
    public async Task ScanAsync_NoRootValue_IgnoresPackage()
    {
        // Arrange
        AddPackages(new RegistryKeySnapshot("GameSaveTrackDelete", new Dictionary<string, string>(), []));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_GameFolderMissing_IgnoresPackage()
    {
        // Arrange
        AddPackages(CreatePackageKey("Missing", Path.Combine(_root, "Missing")));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Fact]
    public async Task ScanAsync_NoGameConfig_IgnoresPackage()
    {
        // Arrange
        var folder = Directory.CreateDirectory(Path.Combine(_root, "NotAGame")).FullName;
        AddPackages(CreatePackageKey("NotAGame", folder));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsSuccess);
        Assert.False(actual.IsPartial);
        Assert.Empty(actual.Value);
    }

    [Theory]
    [InlineData("not xml")]
    [InlineData("<Game><StoreId>123</StoreId></Game>")]
    public async Task ScanAsync_BrokenConfigOrNoName_SkipsOnlyThatGame(string brokenConfig)
    {
        // Arrange
        AddPackages(
            CreatePackageKey("Broken", CreateGameFolder("Broken", brokenConfig)),
            CreatePackageKey("Grounded", CreateGameFolder("Grounded", GroundedConfig)));
        var sut = CreateScanner();
        // Act
        var actual = await sut.ScanAsync(TestContext.Current.CancellationToken);
        // Assert
        Assert.True(actual.IsPartial);
        var game = Assert.Single(actual.Value);
        Assert.Equal("Grounded", game.Name);
    }

    private XboxScanner CreateScanner() =>
        new(NullLogger<XboxScanner>.Instance, _registryReader);

    private string CreateGameFolder(string name, string config)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, name)).FullName;
        File.WriteAllText(Path.Combine(folder, "MicrosoftGame.config"), config);
        return folder;
    }

    private void AddPackages(params RegistryKeySnapshot[] packages) =>
        _registryReader.ReturnLocalMachineKey(PackagesKeyPath,
            new RegistryKeySnapshot("Root", new Dictionary<string, string>(),
                [new RegistryKeySnapshot("{guid}", new Dictionary<string, string>(), packages)]));

    private static RegistryKeySnapshot CreatePackageKey(string name, string root) =>
        new(name,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Root"] = @"\\?\" + root }, []);
}
