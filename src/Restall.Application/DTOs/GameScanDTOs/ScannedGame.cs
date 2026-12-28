// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Entities;

namespace Restall.Application.DTOs.GameScanDTOs;

public sealed record ScannedGame(
    string Name,
    string InstallFolder,
    Game.Platform Platform,
    string? PlatformId,
    string? ExecutableFolderHint = null,
    string? LaunchExecutableHint = null,
    string? KnownExecutableFolder = null);
