// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.DTOs;

internal sealed record RegistryKeySnapshot(
    string Name,
    IReadOnlyDictionary<string, string> StringValues,
    IReadOnlyList<RegistryKeySnapshot> SubKeys);
