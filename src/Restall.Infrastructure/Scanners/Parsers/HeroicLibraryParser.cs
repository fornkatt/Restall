// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using System.Text.Json;

namespace Restall.Infrastructure.Scanners.Parsers;

internal static class HeroicLibraryParser
{
    internal static Result<List<DTOs.Scanners.HeroicLibraryParser>> LibraryParser(string libraryJson, Game.Platform platform)
    {
        var arrayKey = platform switch
        {
            Game.Platform.Epic => "library",
            Game.Platform.GOG => "games",
            _ => throw new ArgumentOutOfRangeException(nameof(platform), "Unsupported Platform")
        };

        try
        {
            List<DTOs.Scanners.HeroicLibraryParser> libraries = [];
            using var doc = JsonDocument.Parse(libraryJson);
            foreach (var entry in doc.RootElement.GetProperty(arrayKey).EnumerateArray())
            {
                var appName = GameScanHelper.ReadJsonString(entry, "app_name");

                var title = GameScanHelper.ReadJsonString(entry, "title");

                libraries.Add(new DTOs.Scanners.HeroicLibraryParser(appName, title));
            }

            return Result<List<DTOs.Scanners.HeroicLibraryParser>>.Success(libraries);
        }
        catch (JsonException ex)
        {
            return Result<List<DTOs.Scanners.HeroicLibraryParser>>.Error($"Could not parse Heroic's {platform} library file",
                ErrorType.JsonParseFailure, ex);
        }
        catch (KeyNotFoundException ex)
        {
            return Result<List<DTOs.Scanners.HeroicLibraryParser>>.Error(
                $"Could not find \"{arrayKey}\" in Heroic's {platform} library file",
                ErrorType.JsonArrayNotFound, ex);
        }
        catch (InvalidOperationException ex)
        {
            return Result<List<DTOs.Scanners.HeroicLibraryParser>>.Error($"Unexpected JSON shape in Heroic's {platform} library file",
                ErrorType.JsonArrayNotFound, ex);
        }
    }
}
