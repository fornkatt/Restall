// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Interfaces.Driven;
using Restall.Infrastructure.Services;

namespace Restall.Infrastructure.Tests.ServiceTests;

public sealed class FileServiceTests : IDisposable
{
    private readonly string _tempDir = Directory.CreateTempSubdirectory("restall-tests-").FullName;

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public void TryDeleteFile_OriginalFilenameDoesNotMatch_ReturnsMismatchAndKeepsFile()
    {
        var filePath = Path.Combine(_tempDir, "renodx-game.addon64");
        File.WriteAllText(filePath, "not an executable");
        var sut = new FileService();

        var actual = sut.TryDeleteFile(filePath, "renodx-");

        Assert.True(actual is Failure<DeleteFileFailure>(DeleteFileFailure.OriginalFilenameMismatch));
        Assert.True(File.Exists(filePath));
    }
}
