// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.Interfaces.Driven;
using System.Collections.Immutable;

namespace Restall.Application.Tests.Fakes;

public sealed class FakeRenoDXModSourceService : IRenoDXModSourceService
{
    private TestPartialResult<ImmutableArray<RenoDXGameMod>, FetchRenoDXModsFailure>? _gameMods;
    private TestPartialResult<ImmutableArray<RenoDXUnrealGenericMod>, FetchRenoDXModsFailure>? _unrealGenericMods;
    private TestPartialResult<ImmutableArray<RenoDXUnityGenericMod>, FetchRenoDXModsFailure>? _unityGenericMods;

    public void ReturnGameMods(ImmutableArray<RenoDXGameMod> gameMods) =>
        _gameMods = new Success<ImmutableArray<RenoDXGameMod>>(gameMods);

    public void ReturnPartialGameMods(ImmutableArray<RenoDXGameMod> gameMods) =>
        _gameMods = new Partial<ImmutableArray<RenoDXGameMod>>(gameMods);

    public void ReturnGameModsFailure() =>
        _gameMods = FetchRenoDXModsFailure.Failure(new FetchRenoDXModsFailure.Unavailable());

    public void ReturnUnrealGenericMods(ImmutableArray<RenoDXUnrealGenericMod> unrealGenericMods) =>
        _unrealGenericMods = new Success<ImmutableArray<RenoDXUnrealGenericMod>>(unrealGenericMods);

    public void ReturnUnityGenericMods(ImmutableArray<RenoDXUnityGenericMod> unityGenericMods) =>
        _unityGenericMods = new Success<ImmutableArray<RenoDXUnityGenericMod>>(unityGenericMods);

    public Task<TestPartialResult<ImmutableArray<RenoDXGameMod>, FetchRenoDXModsFailure>> FetchGameModsAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_gameMods ?? throw new InvalidOperationException("No fake RenoDX game mods are set up"));

    public Task<TestPartialResult<ImmutableArray<RenoDXUnrealGenericMod>, FetchRenoDXModsFailure>>
        FetchUnrealGenericModsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_unrealGenericMods ??
                        throw new InvalidOperationException("No fake RenoDX Unreal generic mods are set up"));

    public Task<TestPartialResult<ImmutableArray<RenoDXUnityGenericMod>, FetchRenoDXModsFailure>>
        FetchUnityGenericModsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_unityGenericMods ??
                        throw new InvalidOperationException("No fake RenoDX Unity generic mods are set up"));
}
