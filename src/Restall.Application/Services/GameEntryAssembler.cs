// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.DTOs;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Stores;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;

namespace Restall.Application.Services;

public sealed partial class GameEntryAssembler
{
    private const Architecture DefaultArchitecture = Architecture.X64;

    private const string DefaultArchitectureHintText =
        "Bitness not detected, the default is 64-bit. Look up which one this game uses.";

    private const string KnownArchitectureHintText = "Recommended for this game. Change it if it is wrong.";

    private readonly ILogger<GameEntryAssembler> _logger;
    private readonly RenoDXCatalog _renoDXCatalog;
    private readonly IUpdateCheckService _updateCheckService;

    public GameEntryAssembler(
        ILogger<GameEntryAssembler> logger,
        RenoDXCatalog renoDXCatalog,
        IUpdateCheckService updateCheckService)
    {
        _logger = logger;
        _renoDXCatalog = renoDXCatalog;
        _updateCheckService = updateCheckService;
    }

    public GameEntry Assemble(Game game)
    {
        var renoDXModDatabase = _renoDXCatalog.ModDatabase;
        var snapshot = _renoDXCatalog.Snapshot;
        var nightlies = _renoDXCatalog.Nightlies;

        var match = RenoDXModMatcher.Match(game.Name, renoDXModDatabase);

        LogRenoDXModMatch(game.Name ?? "Unknown", match);

        var knownArchitecture = ArchitectureRecommender.Recommend(game.ReShade, game.RenoDX, game.DetectedArchitecture,
            match);
        var architecture = knownArchitecture ?? DefaultArchitecture;
        var architectureHintText = GetRecommendedArchitectureHintText(knownArchitecture);
        var pcGamingWikiLink = PCGamingWikiLinkBuilder.CreateGameLink(game.Name, game.PlatformName, game.PlatformId);
        var reShadeFilenameRecommendation = ReShadeFilenameRecommender.Recommend(game.ReShade,
            game.DetectedGraphicsApiFamily, game.MayUseD3D9, pcGamingWikiLink);
        var renoDXEntry = RenoDXEntryBuilder.Build(game.RenoDX, game.HasReShade, game.EngineName, architecture,
            match, renoDXModDatabase.IsGameModListLoaded, snapshot, nightlies);
        var reShadeUpdate = game.ReShade is null ? null : _updateCheckService.CheckReShadeUpdate(game.ReShade);

        return new GameEntry(game, architecture, architectureHintText, reShadeFilenameRecommendation, renoDXEntry,
            reShadeUpdate);
    }

    private static string GetRecommendedArchitectureHintText(Architecture? knownArchitecture) =>
        knownArchitecture is null
            ? DefaultArchitectureHintText
            : KnownArchitectureHintText;

    private void LogRenoDXModMatch(string gameName, RenoDXModMatch match)
    {
        switch (match.Kind)
        {
            case RenoDXModMatch.MatchKind.Exact or RenoDXModMatch.MatchKind.Fuzzy:
                LogRenoDXModMatchFound(gameName, match.ModName, match.Kind);
                break;
            case RenoDXModMatch.MatchKind.Tie:
                LogRenoDXModMatchTie(gameName, string.Join('\n', match.TiedNames
                    .Select(n => $"\"{n}\"")));
                break;
            default:
                LogRenoDXModMatchNotFound(gameName);
                break;
        }
    }
}
