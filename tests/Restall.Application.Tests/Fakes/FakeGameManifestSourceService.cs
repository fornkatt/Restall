// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.ManifestDTOs;
using Restall.Application.Interfaces.Driven;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeGameManifestSourceService : IGameManifestSourceService
{
    private Result<NonGameRules>? _nonGameRules;
    private Result<NonGameExecutableRules>? _nonGameExecutableRules;
    private Result<PreferredExeFolderRules>? _preferredExeFolderRules;

    public void ReturnNonGameRules(NonGameRules nonGameRules) =>
        _nonGameRules = Result<NonGameRules>.Success(nonGameRules);
    public void ReturnNonGameRulesFailure() =>
        _nonGameRules = Result<NonGameRules>.Error("Fake non-game rules failure");

    public void ReturnNonGameExecutableRules(NonGameExecutableRules nonGameExecutableRules) =>
        _nonGameExecutableRules = Result<NonGameExecutableRules>.Success(nonGameExecutableRules);
    public void ReturnNonGameExecutableRulesFailure() =>
        _nonGameExecutableRules = Result<NonGameExecutableRules>.Error("Fake non-game-executables rule failure");

    public void ReturnPreferredExeFolderRules(PreferredExeFolderRules preferredExeFolderRules) =>
        _preferredExeFolderRules = Result<PreferredExeFolderRules>.Success(preferredExeFolderRules);

    public void ReturnPreferredExeFolderRulesFailure() =>
        _preferredExeFolderRules = Result<PreferredExeFolderRules>.Error("Fake preferred exe folders not set up");

    public Task<Result<NonGameRules>> FetchNonGameRulesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_nonGameRules ?? throw new InvalidOperationException("No fake non-game rules are set up"));

    public Task<Result<NonGameExecutableRules>> FetchNonGameExecutableRulesAsync(
        CancellationToken cancellationToken = default)
        => Task.FromResult(_nonGameExecutableRules ??
                           throw new InvalidOperationException("No fake non-game-executable rules are set up"));
    public Task<Result<PreferredExeFolderRules>> FetchPreferredExeFolderRulesAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_preferredExeFolderRules ??
                        throw new InvalidOperationException("No preferred exe folder rules are set up"));
}
