// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later


using Restall.Application.Common;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Interfaces;

namespace Restall.Infrastructure.Services;

internal sealed class EmptyRegistryReader : IRegistryReader
{
    public Result<RegistryKeySnapshot?> ReadLocalMachineKey(string keyPath)
        => Result<RegistryKeySnapshot?>.Success(null);

    public Result<RegistryKeySnapshot?> ReadCurrentUserKey(string keyPath)
        => Result<RegistryKeySnapshot?>.Success(null);
}
