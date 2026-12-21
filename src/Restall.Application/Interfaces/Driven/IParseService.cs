// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.RenoDXDTOs;
using System.Collections.Immutable;

namespace Restall.Application.Interfaces.Driven;

public interface IParseService
{
    Task<ImmutableArray<string>> FetchReShadeVersionsAsync();

    /// <summary>
    /// Fetches the latest RenoDX snapshot release.
    /// <br/>
    /// A snapshot without an addon file list counts as a success, see: <see cref="RenoDXTagInfo.HasAddonFileList"/>.
    /// </summary>
    Task<TestResult<RenoDXTagInfo, FetchRenoDXSnapshotFailure>> FetchRenoDXSnapshotAsync(
        CancellationToken cancellationToken = default);

    Task<Result<ImmutableArray<RenoDXTagInfo>>> FetchRenoDXNightlyTagsAsync(
        CancellationToken cancellationToken = default);
}

public readonly union FetchRenoDXSnapshotFailure(
    FetchRenoDXSnapshotFailure.Unavailable)
{
    public sealed record Unavailable;

    public static Failure<FetchRenoDXSnapshotFailure> Failure(FetchRenoDXSnapshotFailure reason) => new(reason);
}
