// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.Scanners.Common.Enums;

namespace Restall.Infrastructure.Helpers;

internal static class ExecutableFormatReader
{
    private static ReadOnlySpan<byte> WindowsExecutableMagic => "MZ"u8;
    private static ReadOnlySpan<byte> LinuxExecutableMagic => "\u007FELF"u8;

    private static ReadOnlySpan<byte> ShellScriptMagic => "#!"u8;

    internal static ExecutableFormat Read(string path)
    {
        var bytesResult = FileSystemHelper.ReadFirstBytes(path, LinuxExecutableMagic.Length);
        if (!bytesResult.IsSuccess)
            return ExecutableFormat.Unknown;

        var bytes = bytesResult.Value!.AsSpan();

        if (bytes.StartsWith(WindowsExecutableMagic))
            return ExecutableFormat.Windows;
        if (bytes.StartsWith(LinuxExecutableMagic))
            return ExecutableFormat.Linux;
        if (bytes.StartsWith(ShellScriptMagic))
            return ExecutableFormat.ShellScript;

        return ExecutableFormat.Unknown;
    }
}
