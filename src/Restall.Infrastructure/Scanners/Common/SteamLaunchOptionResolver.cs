// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Common.Enums;
using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Scanners.Common;

internal static class SteamLaunchOptionResolver
{
    private const string DefaultLaunchType = "default";
    private static readonly string[] s_supportedOperatingSystems = ["windows", "linux"];
    private static readonly FrozenSet<string> s_nonProgramExtensions = new[]
        { ".bat", ".cmd", ".url", ".html", ".pdf" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    internal static string? ResolveLaunchExecutable(string rootPath, ImmutableArray<SteamLaunchOption> launchOptions)
    {
        var candidates = launchOptions
            .Where(option => !option.OwnsDlc && IsSupportedOs(option.OsList) && !IsNonProgram(option.Executable))
            .Select(option => (option.Type, Path: SteamLayout.GetLaunchExecutablePath(rootPath, option.Executable)))
            .Where(candidate => ExecutableFormatReader.Read(candidate.Path) is ExecutableFormat.Windows)
            .ToList();
        return candidates.FirstOrDefault(c => string.Equals(c.Type, DefaultLaunchType,
                   StringComparison.OrdinalIgnoreCase)).Path
               ?? candidates.FirstOrDefault().Path;
    }

    private static bool IsSupportedOs(string? osList)
        => string.IsNullOrWhiteSpace(osList) ||
           s_supportedOperatingSystems.Any(os => osList.Contains(os, StringComparison.OrdinalIgnoreCase));

    private static bool IsNonProgram(string executable) =>
        s_nonProgramExtensions.Contains(Path.GetExtension(executable));
}
