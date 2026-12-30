// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.ManifestDTOs;
using Restall.Application.Interfaces.Driven;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeGameManifestSourceService : IGameManifestSourceService
{
    private Result<NonGameRules>? _nonGameRules;

    public void ReturnNonGameRules(NonGameRules nonGameRules) =>
        _nonGameRules = Result<NonGameRules>.Success(nonGameRules);
    public void ReturnNonGameRulesFailure() =>
        _nonGameRules = Result<NonGameRules>.Error("Fake non-game rules failure");
    public Task<Result<NonGameRules>> FetchNonGameRulesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_nonGameRules ?? throw new InvalidOperationException("No fake non-game rules are set up"));
}
