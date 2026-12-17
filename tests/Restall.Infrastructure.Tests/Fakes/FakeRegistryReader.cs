// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Interfaces;

namespace Restall.Infrastructure.Tests.Fakes;

internal sealed class FakeRegistryReader : IRegistryReader
{
    private readonly Dictionary<string, Result<RegistryKeySnapshot?>> _localMachine =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Result<RegistryKeySnapshot?>> _currentUser =
        new(StringComparer.OrdinalIgnoreCase);

    public void ReturnLocalMachineKey(string keyPath, RegistryKeySnapshot snapshot) =>
        _localMachine[keyPath] = Result<RegistryKeySnapshot?>.Success(snapshot);
    public void ReturnLocalMachineError(string keyPath, ErrorType errorType) =>
        _localMachine[keyPath] = Result<RegistryKeySnapshot?>.Error("Fake registry error",
            errorType, new UnauthorizedAccessException());
    public void ReturnCurrentUserKey(string keyPath, RegistryKeySnapshot snapshot) =>
        _currentUser[keyPath] = Result<RegistryKeySnapshot?>.Success(snapshot);
    public Result<RegistryKeySnapshot?> ReadLocalMachineKey(string keyPath)
        => _localMachine.GetValueOrDefault(keyPath, Result<RegistryKeySnapshot?>.Success(null));

    public Result<RegistryKeySnapshot?> ReadCurrentUserKey(string keyPath)
        => _currentUser.GetValueOrDefault(keyPath, Result<RegistryKeySnapshot?>.Success(null));
}
