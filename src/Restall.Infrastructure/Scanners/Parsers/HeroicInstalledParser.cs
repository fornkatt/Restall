// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Helpers;
using System.Text.Json;

namespace Restall.Infrastructure.Scanners.Parsers;

internal static class HeroicInstalledParser
{
    internal static Result<List<HeroicInstalledGame>> InstalledParser(string installedJson, Game.Platform platform)
    {
        try
        {
            using var doc = JsonDocument.Parse(installedJson);
            var root = doc.RootElement;
            return Result<List<HeroicInstalledGame>>.Success(platform switch
            {
                Game.Platform.Epic => ReadEpicInstalled(root),
                Game.Platform.GOG => ReadGOGInstalled(root),
                _ => throw new ArgumentOutOfRangeException(nameof(platform), "Unsupported Platform")
            });
        }
        catch (JsonException ex)
        {
            return Result<List<HeroicInstalledGame>>.Error($"Could not parse Heroic's {platform} installed.json",
                ErrorType.JsonParseFailure, ex);

        }
        catch (KeyNotFoundException ex)
        {
            return Result<List<HeroicInstalledGame>>.Error($"Could not find the entries in Heroic's {platform} installed.json",
                ErrorType.JsonArrayNotFound, ex);
        }
        catch (InvalidOperationException ex)
        {
            return Result<List<HeroicInstalledGame>>.Error($"Could not find the entries in Heroic's {platform} installed.json",
                ErrorType.JsonArrayNotFound, ex);
        }
    }

    private static List<HeroicInstalledGame> ReadEpicInstalled(JsonElement root)
    {
        var games = new List<HeroicInstalledGame>();
        foreach (var prop in root.EnumerateObject())
        {
            games.Add(ReadEntry(prop.Value, "app_name"));
        }
        return games;
    }

    private static List<HeroicInstalledGame> ReadGOGInstalled(JsonElement root)
    {
        var games = new List<HeroicInstalledGame>();
        foreach (var entry in root.GetProperty("installed").EnumerateArray())
        {
            games.Add(ReadEntry(entry, "appName"));
        }
        return games;
    }

    private static HeroicInstalledGame ReadEntry(JsonElement entry, string appName) =>
        new(
            GameScanHelper.ReadJsonString(entry, appName),
            GameScanHelper.ReadJsonString(entry, "install_path"),
            entry.TryGetProperty("is_dlc", out var isDlcElement)
            && isDlcElement.ValueKind == JsonValueKind.True
        );

}
