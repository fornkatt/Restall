// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Common.Enums;

namespace Restall.Infrastructure.Tests.HelperTests;

public class ExecutableFormatReaderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Read_LinuxExecutable_ReturnsLinux()
    {
        // Arrange
        var path = Path.Combine(_root, "VampireSurvivors.exe");
        File.WriteAllBytes(path, "\u007FELF"u8.ToArray());

        // Act
        var actual = ExecutableFormatReader.Read(path);

        // Assert
        Assert.Equal(ExecutableFormat.Linux, actual);
    }

    [Fact]
    public void Read_WindowsExecutable_ReturnsWindows()
    {
        // Arrange
        var path = Path.Combine(_root, "sonicfrontiers.exe");
        File.WriteAllBytes(path, "MZ"u8.ToArray());

        // Act
        var actual = ExecutableFormatReader.Read(path);

        // Assert
        Assert.Equal(ExecutableFormat.Windows, actual);
    }

    [Fact]
    public void Read_MissingFile_ReturnsUnknown()
    {
        // Arrange
        var path = Path.Combine(_root, "Missing.exe");

        // Act
        var actual = ExecutableFormatReader.Read(path);

        // Assert
        Assert.Equal(ExecutableFormat.Unknown, actual);
    }

    [Fact]
    public void Read_ShellScript_ReturnShellScript()
    {
        // Arrange
        var path = Path.Combine(_root, "start.sh");
        File.WriteAllBytes(path, "#!/bin/sh\n"u8.ToArray());

        // Act
        var actual = ExecutableFormatReader.Read(path);

        // Assert
        Assert.Equal(ExecutableFormat.ShellScript, actual);
    }
}
