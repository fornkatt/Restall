// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using System.Collections.Immutable;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeGameScanner : IGameScanner
{
    private SourceAvailability _availability = SourceAvailability.Found();
    private Result<ImmutableArray<ScannedGame>>? _scanResult;
    public FakeGameScanner(GameSource source) => Source = source;
    public GameSource Source { get; }
    public int ScanCallCount { get; private set; }
    public void ReturnNotFound() => _availability = SourceAvailability.NotFound();

    public void ReturnAccessDenied(string path) =>
        _availability = SourceAvailability.AccessDenied(path, new UnauthorizedAccessException());

    public void ReturnGames(params ScannedGame[] games) =>
        _scanResult = Result<ImmutableArray<ScannedGame>>.Success([.. games]);

    public void ReturnPartial(WarningType warningType, params ScannedGame[] games) =>
        _scanResult = Result<ImmutableArray<ScannedGame>>.Partial([.. games], warningType: warningType);

    public void ReturnScanFailure(ErrorType errorType) =>
        _scanResult = Result<ImmutableArray<ScannedGame>>.Error("Fake scan failure", errorType);

    public SourceAvailability CheckAvailability() => _availability;

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default)
    {
        ScanCallCount++;
        return Task.FromResult(_scanResult ?? throw new InvalidOperationException("No fake scan result is set up"));
    }
}
