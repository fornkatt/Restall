// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;



namespace Restall.Application.DTOs.GameScanDTOs;

public sealed record SourceAvailability(
    SourcePresence Presence,
    string? ProbedPath = null,
    Exception? Exception = null)
{
    public static SourceAvailability Found(string? path = null) => new(SourcePresence.Found, path);
    public static SourceAvailability NotFound(string? path = null) => new(SourcePresence.NotFound, path);

    public static SourceAvailability AccessDenied(string path, Exception exception) =>
        new(SourcePresence.AccessDenied, path, exception);
}
