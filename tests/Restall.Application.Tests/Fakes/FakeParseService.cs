// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.Interfaces.Driven;
using System.Collections.Immutable;
using static Restall.Application.Common.TestResult;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeParseService : IParseService
{
    private ImmutableArray<string>? _reShadeVersions;
    private TestResult<RenoDXTagInfo, FetchRenoDXSnapshotFailure>? _snapshot;
    private Result<ImmutableArray<RenoDXTagInfo>>? _nightlies;

    public void ReturnReShadeVersions(ImmutableArray<string> reShadeVersions) => _reShadeVersions = reShadeVersions;

    public void ReturnSnapshot(RenoDXTagInfo snapshot) => _snapshot = Ok(snapshot);

    public void ReturnSnapshotFailure() =>
        _snapshot = FetchRenoDXSnapshotFailure.Failure(new FetchRenoDXSnapshotFailure.Unavailable());

    public void ReturnNightlies(ImmutableArray<RenoDXTagInfo> nightlies) =>
        _nightlies = Result<ImmutableArray<RenoDXTagInfo>>.Success(nightlies);

    public Task<ImmutableArray<string>> FetchReShadeVersionsAsync() =>
        Task.FromResult(_reShadeVersions ?? throw new InvalidOperationException("No fake ReShade versions are set up"));

    public Task<TestResult<RenoDXTagInfo, FetchRenoDXSnapshotFailure>> FetchRenoDXSnapshotAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_snapshot ?? throw new InvalidOperationException("No fake snapshot is set up"));

    public Task<Result<ImmutableArray<RenoDXTagInfo>>> FetchRenoDXNightlyTagsAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_nightlies ?? throw new InvalidOperationException("No fake Nightlies are set up"));
}
