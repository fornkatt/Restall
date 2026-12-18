// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;

namespace Restall.Domain.Entities;

public sealed class Game
{
    public enum Platform { Unknown, Steam, Epic, GOG, Ubisoft, EA, Xbox, Custom }
    public enum Engine { Unknown, Unreal, Unity }

    // TODO: null Name, ExecutablePath and InstallFolder are malformed, consider skipping them and making non-nullable
    // TODO: INCLUDE APPID
    // TODO: CREATE DTO => SCANNEDGAME
    public string? Name { get; init; }
    public Platform PlatformName { get; set; } = Platform.Unknown;
    public Engine EngineName { get; set; } = Engine.Unknown;
    public string? ExecutablePath { get; set; }
    public string? InstallFolder { get; set; }
    public string? PlatformId { get; init; }
    public string? ThumbnailPathString { get; set; }
    public string? GameCoverPathString { get; set; }
    public RenoDX? RenoDX { get; set; }
    public ReShade? ReShade { get; set; }
    public Architecture? DetectedArchitecture { get; set; }
    public GraphicsApiFamily? DetectedGraphicsApiFamily { get; set; }
    public bool MayUseD3D9 { get; set; }

    public bool HasRenoDX => RenoDX is not null;
    public bool HasReShade => ReShade is not null;
}
