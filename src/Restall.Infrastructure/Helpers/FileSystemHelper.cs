// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;

namespace Restall.Infrastructure.Helpers;

internal static class FileSystemHelper
{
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

    internal static Result<string[]> GetDirectories(string directory)
    {
        try
        {
            return Result<string[]>.Success(Directory.GetFiles(directory));
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<string[]>.Error($"\"{directory}\" not found", ErrorType.DirectoryNotFound, ex);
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

    internal static Result<string[]> GetFiles(string directory, string searchPattern)
    {
        try
        {
            return Result<string[]>.Success(Directory.GetFiles(directory, searchPattern));
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<string[]>.Error($"\"{directory}\" not found", ErrorType.DirectoryNotFound, ex);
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

    internal static Result<string> ResolveLink(string path)
    {
        try
        {
            var target = Directory.ResolveLinkTarget(path, returnFinalTarget: false);
            return Result<string>.Success(target?.FullName ?? path);
        }
        catch (FileNotFoundException ex)
        {
            return Result<string>.Error($"Could not find \"{path}\"", ErrorType.DirectoryNotFound, ex);
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<string>.Error($"Could not find \"{path}\"", ErrorType.DirectoryNotFound, ex);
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
}
