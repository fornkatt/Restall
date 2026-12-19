// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Infrastructure.DTOs;
using System.Text.Json;
using System.Text.RegularExpressions;


namespace Restall.Infrastructure.Helpers;

internal static class GameScanHelper
{
    internal static SourceAvailability GetPathAvailability(string path)
    {
        try
        {
            File.GetAttributes(path);
            return SourceAvailability.Found(path);
        }
        catch (UnauthorizedAccessException ex)
        {
            return SourceAvailability.AccessDenied(path, ex);
        }
        catch (FileNotFoundException)
        {
            return SourceAvailability.NotFound(path);
        }
        catch (DirectoryNotFoundException)
        {
            return SourceAvailability.NotFound(path);
        }
    }

    internal static string? GetStringValue(Result<RegistryKeySnapshot?> keyResult, string valueName) =>
        keyResult.Value?.StringValues.GetValueOrDefault(valueName) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;


    internal static string PickCandidatePath(params string[] candidatePaths)
    {
        var candidates = candidatePaths.Select(GetPathAvailability).ToArray();
        var picked = candidates.FirstOrDefault(c => c.Presence is SourcePresence.Found)
                     ?? candidates.FirstOrDefault(c => c.Presence is SourcePresence.AccessDenied)
                     ?? candidates[0];
        return picked.ProbedPath!;
    }

    internal static string? NormalizePath(string? path)
        => NormalizePath(path, Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    internal static string? NormalizePath(string? path, char separator, char altSeparator)
    {
        if (string.IsNullOrEmpty(path)) return null;
        return path.Replace(altSeparator, separator).Trim().TrimEnd(separator);
    }

    internal static string? ExtractVdfValue(string vdfContent, string key)
        => Regex.Match(vdfContent, $@"""{Regex.Escape(key)}""\s+""([^""]+)""",
            RegexOptions.IgnoreCase) is { Success: true } m
            ? m.Groups[1].Value
            : null;

    internal static string ReadJsonString(JsonElement json, string key) =>
        json.TryGetProperty(key, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
              ?? string.Empty
            : string.Empty;


    internal static string[] GetPreferredExeSubFolders() =>
    [
        // "bin",
        Path.Combine("bin", "x64_dx12"),
        Path.Combine("bin", "x64"),
        Path.Combine("bin", "x86"),
        Path.Combine("bin", "win64"),
        Path.Combine("bin", "Win64_Shipping_Client")
    ];
}
