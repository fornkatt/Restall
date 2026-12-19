// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Entities;

namespace Restall.Application.Interfaces.Driven;

public interface IPathService
{
    IReadOnlyList<string> GetSteamLinuxPaths();
    string GetEpicInstallPath();
    string GetHeroicPath();
    string GetHeroicInstalledPath(Game.Platform platform);
    string GetHeroicStoreCache(Game.Platform platform, string destination);
}
