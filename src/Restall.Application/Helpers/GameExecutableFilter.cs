// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs;

namespace Restall.Application.Helpers;

//TODO: CREATE MANIFEST FOR NONGAMEEXECUTABLE, NONGAME AND GETPREFERREDEXESUBFOLDERS
public static class GameExecutableFilter
{
    private static readonly string[] s_nonGameKeywords =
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
    ];

    internal static bool NonGameExecutable(GameExecutable executable) =>
        NonGameExecutable(Path.GetFileNameWithoutExtension(executable.Filename));

    public static bool NonGameExecutable(string exeNameWithoutExtension)
    {
        foreach (var keyword in s_nonGameKeywords)
        {
            if (exeNameWithoutExtension.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
