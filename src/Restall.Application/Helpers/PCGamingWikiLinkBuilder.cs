// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Domain.Entities;

namespace Restall.Application.Helpers;

internal static class PCGamingWikiLinkBuilder
{
    private const string LinkLabel = "Open PCGamingWiki";
    private const string SteamAppIdRedirectUrl = "https://pcgamingwiki.com/api/appid.php?appid=";
    private const string NameSearchUrl = "https://pcgamingwiki.com/w/index.php?search=";

    internal static WebLink? CreateGameLink(string? name, Game.Platform platform, string? platformId)
    {
        if (IsSteamAppId(platform, platformId))
            return CreateLink(SteamAppIdRedirectUrl + platformId);

        if (string.IsNullOrWhiteSpace(name))
            return null;

        return CreateLink(NameSearchUrl + Uri.EscapeDataString(name));
    }

    private static bool IsSteamAppId(Game.Platform platform, string? platformId) =>
        platform == Game.Platform.Steam
        && !string.IsNullOrEmpty(platformId)
        && platformId.All(char.IsAsciiDigit);

    private static WebLink? CreateLink(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
            ? new WebLink(LinkLabel, uri)
            : null;
}
