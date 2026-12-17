// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Win32;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Infrastructure.DTOs;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.RegularExpressions;


namespace Restall.Infrastructure.Helpers;

internal static class GameScanHelper
{
    private const string SoftwareRegistryPath = @"SOFTWARE\";
    private const string Wow64RegistryPath = @"SOFTWARE\Wow6432Node\";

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

    internal static Result<string> ReadAllText(string path)
    {
        try
        {
            return Result<string>.Success(File.ReadAllText(path));
        }
        catch (FileNotFoundException ex)
        {
            return Result<string>.Error($"\"{path}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<string>.Error($"\"{path}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result<string>.Error($"No permission to read \"{path}\"", ErrorType.PermissionDenied, ex);
        }
        catch (IOException ex)
        {
            return Result<string>.Error($"Failed to read \"{path}\"", ErrorType.FileSystemError, ex);
        }
    }
    internal static Result<string[]> GetFiles(string directory, string searchPattern)
    {
        try
        {
            return Result<string[]>.Success(Directory.GetFiles(directory, searchPattern));
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<string[]>.Error($"\"{directory}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result<string[]>.Error($"No permission to list \"{directory}\"", ErrorType.PermissionDenied, ex);
        }
        catch (IOException ex)
        {
            return Result<string[]>.Error($"Failed to list \"{directory}\"", ErrorType.FileSystemError, ex);
        }
    }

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

    [SupportedOSPlatform("windows")]
    internal static RegistryKey? GetOpenRegistryKey(string keyPath)
    {
        try
        {
            var fullPath = keyPath.StartsWith(SoftwareRegistryPath, StringComparison.OrdinalIgnoreCase)
                ? keyPath
                : SoftwareRegistryPath + keyPath;

            var key = Registry.LocalMachine.OpenSubKey(fullPath);
            if (key is not null) return key;

            var wow64Path = fullPath.Replace(SoftwareRegistryPath, Wow64RegistryPath);
            return Registry.LocalMachine.OpenSubKey(wow64Path);
        }
        catch
        {
            return null;
        }
    }

    [SupportedOSPlatform("windows")]
    internal static string? GetRegistryValue(RegistryKey key, params string[] valueNames)
    {
        foreach (var name in valueNames)
        {
            if (key.GetValue(name) is string value && !string.IsNullOrEmpty(value))
                return value;
        }

        return null;
    }

    internal static bool NonGame(string name)
    {
        var nonGameArray = new HashSet<string>
        {
            "Proton",
            "Steam Linux Runtime",
            "Steamworks Common Redistributables",
            "Exodus SDK",
            "DotNET",
            "__Installer",
            "_CommonRedist",
            "UE_",
            "Lossless Scaling",
            "SteamVR",
            "DigitalCompanion"
        };
        if (nonGameArray.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase)))
            return true;

        var nonGameSuffixes = new HashSet<string>
        {
            "Demo",
            "demo",
            "Beta",
            "beta",
            "Playtest",
            "playtest",
            "Dedicated Server"
        };
        return nonGameSuffixes.Any(s => name.EndsWith(s, StringComparison.OrdinalIgnoreCase));
    }

    internal static string[] GetPreferredExeSubFolders() =>
    [
        "bin",
        Path.Combine("bin", "x64_dx12"),
        Path.Combine("bin", "x64"),
        Path.Combine("bin", "x86"),
        Path.Combine("bin", "win64"),
        Path.Combine("bin", "Win64_Shipping_Client")
    ];
}
