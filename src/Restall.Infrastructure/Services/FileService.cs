// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Interfaces.Driven;
using Restall.Infrastructure.Helpers;
using static Restall.Application.Common.TestResult;
using static Restall.Application.Interfaces.Driven.DeleteFileFailure;

namespace Restall.Infrastructure.Services;

internal sealed class FileService : IFileService
{
    public bool FileExists(string filePath) =>
        File.Exists(filePath);

    public TestResult<DeleteFileFailure> TryDeleteFile(string path, string? verifyOriginalFilename = null)
    {
        if (!File.Exists(path))
            return Failure(new FileNotFound());

        try
        {
            if (verifyOriginalFilename is not null)
            {
                var originalFilename = PeVersionHelper.GetVersionInfo(path)?.OriginalFilename;

                if (originalFilename?.StartsWith(verifyOriginalFilename, StringComparison.OrdinalIgnoreCase) != true)
                    return Failure(new OriginalFilenameMismatch());
            }

            File.Delete(path);

            return Ok();
        }
        catch (UnauthorizedAccessException ex)
        {
            return Failure(new PermissionDenied(ex));
        }
        catch (IOException ex)
        {
            return Failure(new FileSystemError(ex));
        }
    }
}
