// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Common.Enums;
using System.Collections.Immutable;

namespace Restall.Infrastructure.Scanners.Common;

internal static class SteamNativeBuildFilter
{
    internal static bool IsNativeBuild(string rootPath, ImmutableArray<SteamLaunchOption> launchOptions)
    {
        var foundLinuxBuild = false;
        foreach (var option in launchOptions)
        {
            if (option.OwnsDlc) continue;
            var path = SteamLayout.GetLaunchExecutablePath(rootPath, option.Executable);

            var format = ExecutableFormatReader.Read(path);

            if (format is ExecutableFormat.Windows)
                return false;
            if (format is ExecutableFormat.Linux or ExecutableFormat.ShellScript)
                foundLinuxBuild = true;
        }

        return foundLinuxBuild;
    }
}
