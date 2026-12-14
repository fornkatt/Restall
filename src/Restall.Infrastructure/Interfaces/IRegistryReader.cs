// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Infrastructure.DTOs;

namespace Restall.Infrastructure.Interfaces;

internal interface IRegistryReader
{
    Result<RegistryKeySnapshot?> ReadLocalMachineKey(string keyPath);
    Result<RegistryKeySnapshot?> ReadCurrentUserKey(string keyPath);
}
