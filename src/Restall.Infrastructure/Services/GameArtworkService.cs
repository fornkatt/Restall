// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;


namespace Restall.Infrastructure.Services;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate

// TODO(logging-refactor): just swap the logging implementations
internal sealed partial class GameArtworkService : IGameArtworkService
{
    private const string ArtworkFolderName = "Artwork";
    private const string CoverFilename = "cover.png";
    private const string IconFilename = "icon.png";

    private readonly IGameCoverService _gameCoverService;
    private readonly IGameIconService _gameIconService;
    private readonly ILogger<GameArtworkService> _logger;
    private readonly string _artworkDirectory;

    public GameArtworkService(
        IGameCoverService gameCoverService,
        IGameIconService gameIconService,
        ILogger<GameArtworkService> logger,
        string cacheDirectory)
    {
        _artworkDirectory = Path.Combine(cacheDirectory, ArtworkFolderName);
        _gameCoverService = gameCoverService;
        _gameIconService = gameIconService;
        _logger = logger;
    }

    public async Task EnrichGameArtworkAsync(Game game)
    {
        try
        {
            var slug = GameNameHelper.NormalizeName(game.Name ?? string.Empty);
            var gameArtworkDirectory = Path.Combine(_artworkDirectory, slug);
            var coverPath = Path.Combine(gameArtworkDirectory, CoverFilename);
            var iconPath = Path.Combine(gameArtworkDirectory, IconFilename);

            Directory.CreateDirectory(gameArtworkDirectory);

            await _gameCoverService.DownloadCoverIfMissingAsync(game, coverPath);

            if (!File.Exists(iconPath))
            {
                if (game.ThumbnailPathString is not null && File.Exists(game.ThumbnailPathString))
                    File.Copy(game.ThumbnailPathString, iconPath, overwrite: true);
                else
                    await _gameIconService.ExtractIconIfMissingAsync(game.ExecutablePath, game.Name, iconPath);
            }

            game.GameCoverPathString = File.Exists(coverPath) ? coverPath : string.Empty;
            game.ThumbnailPathString = File.Exists(iconPath) ? iconPath : string.Empty;
        }
        catch (Exception ex)
        {
            LogGameArtworkEnrichmentFailure(game.Name ?? "Unknown", ex);
        }
    }
}
