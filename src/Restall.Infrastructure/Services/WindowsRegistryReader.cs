// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Win32;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Interfaces;
using System.Runtime.Versioning;
using System.Security;

namespace Restall.Infrastructure.Services;

[SupportedOSPlatform("windows")]
internal sealed class WindowsRegistryReader : IRegistryReader
{
    public Result<RegistryKeySnapshot?> ReadLocalMachineKey(string keyPath) =>
        ReadKey(Registry.LocalMachine, keyPath);

    public Result<RegistryKeySnapshot?> ReadCurrentUserKey(string keyPath) =>
        ReadKey(Registry.CurrentUser, keyPath);

    private static Result<RegistryKeySnapshot?> ReadKey(RegistryKey root, string keyPath)
    {
        try
        {
            using var key = root.OpenSubKey(keyPath);
            return Result<RegistryKeySnapshot?>.Success(key is null ? null : CreateSnapshot(key, keyPath));
        }
        catch (SecurityException ex)
        {
            return Result<RegistryKeySnapshot?>.Error($"No permission to read {root.Name}\\{keyPath}",
                ErrorType.PermissionDenied, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result<RegistryKeySnapshot?>.Error($"No permission to read {root.Name}\\{keyPath}",
                ErrorType.PermissionDenied, ex);
        }
        catch (IOException ex)
        {
            return Result<RegistryKeySnapshot?>.Error($"Failed to read {root.Name}\\{keyPath}",
                ErrorType.RegistryReadFailure, ex);
        }
    }

    private static RegistryKeySnapshot CreateSnapshot(RegistryKey key, string name)
    {
        var stringValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var valueName in key.GetValueNames())
        {
            if (key.GetValue(valueName) is string value)
                stringValues[valueName] = value;
        }

        List<RegistryKeySnapshot> subKeys = [];
        foreach (var subKeyName in key.GetSubKeyNames())
        {
            using var subKey = key.OpenSubKey(subKeyName);
            if (subKey is not null)
                subKeys.Add(CreateSnapshot(subKey, subKeyName));
        }

        return new RegistryKeySnapshot(name, stringValues, subKeys);
    }
}
