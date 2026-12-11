// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.DTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using System.Collections.Concurrent;

namespace Restall.Infrastructure.Services;

// TODO: Look for more options to refactor this.
// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
// TODO(logging-refactor): just swap the logging implementations
// TODO: Get rid of MaxDegreeOfParallelism with measuring and caching the exe,
// TODO: engine and bitness per installfolder
// TODO: Create local DB to check only new or changed games get inspected.

internal sealed partial class GameDetectionService : IGameDetectionService
{
    private readonly IEnumerable<IPlatformScannerService> _platformScannerService;
    private readonly IEngineDetectionService _engineDetectionService;
    private readonly ILogger<GameDetectionService> _logger;

    private static readonly ParallelOptions s_engineParallelOptions = new() { MaxDegreeOfParallelism = 2 };

    public GameDetectionService(
        IEnumerable<IPlatformScannerService> platformScannerService,
        IEngineDetectionService engineDetectionService,
        ILogger<GameDetectionService> logger
    )
    {
        _engineDetectionService = engineDetectionService;
        _platformScannerService = platformScannerService;
        _logger = logger;
    }

    public async Task<GameScanResultDto> FindGamesAsync(IProgress<GameScanProgressReportDto>? progress = null)
    {
        try
        {
            var scanners = _platformScannerService.ToList();
            var totalScanners = scanners.Count;
            var completed = 0;
            var allGames = new List<Game>();
            var allErrors = new List<string>();

            foreach (var scanner in scanners)
            {
                var result = await scanner.ScanAsync();
                completed++;
                allGames.AddRange(result.Games);

                if (result.Message is not null)
                    allErrors.Add(result.Message);

                LogScannerComplete(result.Platform.ToString(), result.Games.Count);

                progress?.Report(new GameScanProgressReportDto(
                    CompletedPlatform: result.Platform.ToString(),
                    ScannersCompleted: completed,
                    TotalScanners: totalScanners,
                    IsSuccess: result.IsSuccess,
                    Message: result.Message
                ));
            }

            var deduped = DeduplicateLegacy(allGames);

            var engineCache = new ConcurrentDictionary<(string root, Game.Platform platform),
                (string? path, Game.Engine engine)>();

            await Task.Run(() =>
            {
                Parallel.ForEach(deduped, s_engineParallelOptions, game =>
                {
                    if (game is null || string.IsNullOrWhiteSpace(game.InstallFolder)) return;
                    try
                    {
                        var searchRoot = string.IsNullOrWhiteSpace(game.ExecutablePath)
                            ? game.InstallFolder
                            : game.ExecutablePath;
                        var normalized = GameScanHelper.NormalizePath(searchRoot);
                        if (string.IsNullOrEmpty(normalized)) return;
                        var rootKey = (normalized.ToLowerInvariant(), game.PlatformName);

                        if (engineCache.TryGetValue(rootKey, out var cached))
                        {
                            game.ExecutablePath = cached.path;
                            game.EngineName = cached.engine;
                            return;
                        }

                        if (game.PlatformName == Game.Platform.Xbox)
                        {
                            var (_, engine) = _engineDetectionService.DetectExecutablePathAndEngine(searchRoot,
                                game.PlatformName);
                            game.EngineName = engine;
                            engineCache[rootKey] = (game.ExecutablePath, engine);
                            return;
                        }

                        var (executablePath, detectedEngine) =
                            _engineDetectionService.DetectExecutablePathAndEngine(searchRoot, game.PlatformName);

                        game.ExecutablePath = executablePath;
                        game.EngineName = detectedEngine;
                        engineCache[rootKey] = (executablePath, detectedEngine);
                    }
                    catch (Exception ex)
                    {
                        LogExecutablePathDetectionFailure(game.Name ?? "Unknown", game.InstallFolder, ex);
                    }
                });
            });

            var validGames = deduped
                .Where(g => g is not null && !string.IsNullOrWhiteSpace(g.ExecutablePath))
                .ToList();


            return new GameScanResultDto(
                Platform: Game.Platform.Unknown,
                Games: validGames!,
                IsSuccess: validGames.Count > 0,
                Message: allErrors.Count > 0 ? string.Join("; ", allErrors) : null);
        }
        catch (Exception ex)
        {
            LogLibrariesScanFailure(ex);
            return new GameScanResultDto(
                Platform: Game.Platform.Unknown,
                Games: [],
                IsSuccess: false,
                Message: "Failed to scan game libraries. Please try rescanning.");
        }
    }

    // TODO(scanner-refactor): temporary, deleted with this class in Phase E.
    private static List<Game> DeduplicateLegacy(IEnumerable<Game> games) =>
    [
        ..games
            .GroupBy(g => g.InstallFolder, StringComparer.OrdinalIgnoreCase)
            .SelectMany(s => s.GroupBy(g => g.ExecutablePath, StringComparer.OrdinalIgnoreCase))
            .Select(g => g.OrderByDescending(x => x.PlatformId != null).First())
    ];

}


