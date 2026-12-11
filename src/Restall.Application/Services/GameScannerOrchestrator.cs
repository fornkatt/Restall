// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;

namespace Restall.Application.Services;

public sealed class GameScannerOrchestrator
{
    private readonly IEnumerable<IGameScanner> _gameScanners;

    public GameScannerOrchestrator(
        IEnumerable<IGameScanner> gameScanners)
    {
        _gameScanners = gameScanners;
    }

    public async Task<GameScanReport> ScanAsync(IProgress<GameScanProgressReport>? progress = null)
    {
        List<IGameScanner> foundScanners = [];
        List<DeniedGameSource> deniedSources = [];

        foreach (var scanner in _gameScanners)
        {
            var availability = scanner.CheckAvailability();
            if (availability.Presence is SourcePresence.Found)
                foundScanners.Add(scanner);
            else if (availability.Presence is SourcePresence.AccessDenied)
                deniedSources.Add(new DeniedGameSource(scanner.Source, availability.ProbedPath,
                    availability.Exception));
        }

        List<ScannedGame> scannedGames = [];
        List<FailedGameSource> failedSources = [];
        List<IncompleteGameSource> incompleteGameSources = [];
        var completedCount = 0;

        foreach (var scanner in foundScanners)
        {
            var result = await scanner.ScanAsync();
            if (result.IsSuccess)
                scannedGames.AddRange(result.Value);
            else
                failedSources.Add(new FailedGameSource(scanner.Source, result.ErrorType, result.Message,
                    result.Exception));

            if (result.IsPartial)
                incompleteGameSources.Add(new IncompleteGameSource(scanner.Source, result.WarningType));
            completedCount++;
            progress?.Report(new GameScanProgressReport(GameSourceNames.GetDisplayName(scanner.Source), completedCount,
                foundScanners.Count));
        }

        return new GameScanReport(ScannedGameMerger.Merge(scannedGames), [.. deniedSources],
            [.. failedSources], [.. incompleteGameSources]);
    }
}
