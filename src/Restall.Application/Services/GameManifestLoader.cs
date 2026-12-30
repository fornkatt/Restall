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
        var nonGameRulesTask = _gameManifestSourceService.FetchNonGameRulesAsync(cancellationToken);
        var nonGameExecutableRulesTask = _gameManifestSourceService.FetchNonGameExecutableRulesAsync(cancellationToken);
        var preferredExeFoldersRulesTask =
            _gameManifestSourceService.FetchPreferredExeFolderRulesAsync(cancellationToken);
        await Task.WhenAll(nonGameRulesTask, nonGameExecutableRulesTask, preferredExeFoldersRulesTask);

        var nonGameRulesResult = nonGameRulesTask.Result;
        if (nonGameRulesResult.IsSuccess)
            _gameManifestCatalog.LoadNonGameRules(nonGameRulesResult.Value!);

        var nonGameExecutableRulesResult = nonGameExecutableRulesTask.Result;
        if (nonGameExecutableRulesResult.IsSuccess)
            _gameManifestCatalog.LoadNonGameExecutableRules(nonGameExecutableRulesResult.Value!);

        var preferredExeFolderRulesResult = preferredExeFoldersRulesTask.Result;
        if (preferredExeFolderRulesResult.IsSuccess)
            _gameManifestCatalog.LoadPreferredExeFolderRules(preferredExeFolderRulesResult.Value!);

    }
}
