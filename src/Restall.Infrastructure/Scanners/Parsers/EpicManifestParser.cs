// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Helpers;
using System.Text.Json;

namespace Restall.Infrastructure.Scanners.Parsers;

internal static class EpicManifestParser
{
    internal static Result<EpicManifest> ManifestParser(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            return Result<EpicManifest>.Success(new EpicManifest(
                GameScanHelper.ReadJsonString(root, "DisplayName"),
                GameScanHelper.ReadJsonString(root, "InstallLocation"),
                GameScanHelper.ReadJsonString(root, "AppName")));

        }
        catch (JsonException ex)
        {
            return Result<EpicManifest>.Error("Could not parse Epic manifest", ErrorType.JsonParseFailure, ex);
        }
        catch (InvalidOperationException ex)
        {
            return Result<EpicManifest>.Error("Unexpected JSON shape in Epic Manifest", ErrorType.JsonParseFailure, ex);
        }
    }
}
