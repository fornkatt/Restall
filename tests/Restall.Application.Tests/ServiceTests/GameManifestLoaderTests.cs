// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.ManifestDTOs;
using Restall.Application.Helpers;
using Restall.Application.Services;
using Restall.Application.Stores;
using Restall.Application.Tests.Fakes;

namespace Restall.Application.Tests.ServiceTests;

public class GameManifestLoaderTests
{
    private readonly FakeGameManifestSourceService _source = new();
    private readonly GameManifestCatalog _catalog = new();

    [Fact]
    public async Task LoadAsync_FetchFails_KeepsDefaultRules()
    {
        _source.ReturnNonGameRulesFailure();
        _source.ReturnNonGameExecutableRulesFailure();
        _source.ReturnPreferredExeFolderRulesFailure();
        var sut = CreateLoader();

        await sut.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Same(NonGameFilter.Default, _catalog.NonGameRules);
        Assert.Same(GameExecutableFilter.Default, _catalog.NonGameExecutableRules);
        Assert.Same(PreferredExeFolders.Default, _catalog.PreferredExeFolderRules);
    }

    [Fact]
    public async Task LoadAsync_FetchSucceeds_LoadsFetchedRules()
    {
        var expectedNonGameRules = new NonGameRules(["Test Tool"], ["Test Suffix"]);
        var expectedNonGameExecutableRules = new NonGameExecutableRules(["TestLauncher"]);
        var expectedPreferredExeFolderRules = new PreferredExeFolderRules(["TestFolder"]);
        _source.ReturnNonGameRules(expectedNonGameRules);
        _source.ReturnNonGameExecutableRules(expectedNonGameExecutableRules);
        _source.ReturnPreferredExeFolderRules(expectedPreferredExeFolderRules);
        var sut = CreateLoader();

        await sut.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Same(expectedNonGameRules, _catalog.NonGameRules);
        Assert.Same(expectedNonGameExecutableRules, _catalog.NonGameExecutableRules);
        Assert.Same(expectedPreferredExeFolderRules, _catalog.PreferredExeFolderRules);
    }

    [Fact]
    public async Task LoadAsync_OneFetchFails_LoadsTheOther()
    {
        var expected = new NonGameExecutableRules(["TestLauncher"]);
        _source.ReturnNonGameRulesFailure();
        _source.ReturnNonGameExecutableRules(expected);
        _source.ReturnPreferredExeFolderRulesFailure();
        var sut = CreateLoader();

        await sut.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Same(NonGameFilter.Default, _catalog.NonGameRules);
        Assert.Same(PreferredExeFolders.Default, _catalog.PreferredExeFolderRules);
        Assert.Same(expected, _catalog.NonGameExecutableRules);
    }

    private GameManifestLoader CreateLoader() => new(_source, _catalog);
}
