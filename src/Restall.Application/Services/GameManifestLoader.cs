// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Interfaces.Driven;
using Restall.Application.Stores;

namespace Restall.Application.Services;

public sealed class GameManifestLoader
{
    private readonly IGameManifestSourceService _gameManifestSourceService;
    private readonly GameManifestCatalog _gameManifestCatalog;

    public GameManifestLoader(
        IGameManifestSourceService gameManifestSourceService,
        GameManifestCatalog gameManifestCatalog)
    {
        _gameManifestSourceService = gameManifestSourceService;
        _gameManifestCatalog = gameManifestCatalog;
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var nonGamesResult = await _gameManifestSourceService.FetchNonGameRulesAsync(cancellationToken);
        if (!nonGamesResult.IsSuccess)
            return;
        _gameManifestCatalog.LoadNonGameRules(nonGamesResult.Value!);
    }

}
