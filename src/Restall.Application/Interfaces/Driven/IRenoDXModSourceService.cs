// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.RenoDXDTOs;
using System.Collections.Immutable;

namespace Restall.Application.Interfaces.Driven;

public interface IRenoDXModSourceService
{
    /// <summary>
    /// Fetches supported RenoDX mods from a JSON database.
    /// Partial means some entries could not be read and were skipped.
    /// </summary>
    Task<TestPartialResult<ImmutableArray<RenoDXGameMod>, FetchRenoDXModsFailure>> FetchGameModsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches known supported RenoDX Unreal generic mods from a JSON database.
    /// Partial means some entries could not be read and were skipped.
    /// </summary>
    Task<TestPartialResult<ImmutableArray<RenoDXUnrealGenericMod>, FetchRenoDXModsFailure>> FetchUnrealGenericModsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Fetches known supported RenoDX Unity generic mods from a JSON database.
    /// Partial means some entries could not be read and were skipped.
    /// </summary>
    Task<TestPartialResult<ImmutableArray<RenoDXUnityGenericMod>, FetchRenoDXModsFailure>> FetchUnityGenericModsAsync(
        CancellationToken cancellationToken = default);
}

public readonly union FetchRenoDXModsFailure(
    FetchRenoDXModsFailure.Unavailable)
{
    public sealed record Unavailable;

    public static Failure<FetchRenoDXModsFailure> Failure(FetchRenoDXModsFailure reason) => new(reason);
}
