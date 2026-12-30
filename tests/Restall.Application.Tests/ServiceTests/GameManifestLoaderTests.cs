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
    [Fact]
    public async Task LoadAsync_FetchFails_KeepsDefaultRules()
    {
        var source = new FakeGameManifestSourceService();
        source.ReturnNonGameRulesFailure();
        var catalog = new GameManifestCatalog();
        var sut = new GameManifestLoader(source, catalog);

        await sut.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Same(NonGameFilter.Default, catalog.NonGameRules);
    }

    [Fact]
    public async Task LoadAsync_FetchSucceeds_LoadsFetchedRules()
    {
        var expected = new NonGameRules(["Test Tool"], ["Test Suffix"]);
        var source = new FakeGameManifestSourceService();
        source.ReturnNonGameRules(expected);
        var catalog = new GameManifestCatalog();
        var sut = new GameManifestLoader(source, catalog);

        await sut.LoadAsync(TestContext.Current.CancellationToken);

        Assert.Same(expected, catalog.NonGameRules);
    }

}
