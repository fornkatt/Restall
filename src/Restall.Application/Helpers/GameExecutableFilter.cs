// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;
using Restall.Application.DTOs.ManifestDTOs;

namespace Restall.Application.Helpers;

//TODO: CREATE MANIFEST FOR NONGAMEEXECUTABLE, NONGAME AND GETPREFERREDEXESUBFOLDERS
public static class GameExecutableFilter
{
    public static readonly NonGameExecutableRules Default = new(
        [
            "UbisoftConnectInstaller",
            "EpicOnlineServiceInstaller",
            "DirectXSetup",
            "EOSBootstrapper",
            "DXSETUP",
            "vcredist",
            "UnityCrashHandler",
            "CrashReportClient",
            "launcher",
            "helper",
            "crashmsg",
            "crashpad",
            "crashreport",
            "setup",
            "install",
            "unins",
            "redist",
            "DedicatedServer"
        ]
    );


    internal static bool NonGameExecutable(GameExecutable executable, NonGameExecutableRules rules) =>
        NonGameExecutable(Path.GetFileNameWithoutExtension(executable.Filename), rules);

    public static bool NonGameExecutable(string exeNameWithoutExtension, NonGameExecutableRules rules) =>
        rules.Keywords.Any(k => exeNameWithoutExtension.Contains(k, StringComparison.OrdinalIgnoreCase));
}
