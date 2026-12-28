// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;

namespace Restall.Infrastructure.Helpers;

/// <summary>
///The FileSystemHelper reads the files and folders across all scanners and returns the Result instead of throwing.
/// <br/>
/// OpenRead: opens the file as a stream for binary files for AppInfo and the caller must dispose the stream.
/// <br/>
/// ReadAllText: reads a whole manifest or a config file.
/// <br/>
/// GetDirectories: Lists the full paths of the folders directly inside the folder.
/// <br/>
/// GetFiles: Lists the full paths of the files directly inside the folder that's matching the search pattern.
/// <br/>
/// ResolveLink: Returns the folder that a link points to, I am using this for the junctions Xbox are using
/// <br/> and returns the same path if the folder is not the link.
/// </summary>
internal static class FileSystemHelper
{
    private static readonly EnumerationOptions s_anyCasing = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        IgnoreInaccessible = false,
        AttributesToSkip = 0,
    };

    internal static Result<byte[]> ReadFirstBytes(string path, int count)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            var buffer = new byte[count];
            var read = stream.ReadAtLeast(buffer, count, throwOnEndOfStream: false);
            return Result<byte[]>.Success(buffer[..read]);
        }
        catch (FileNotFoundException ex)
        {
            return Result<byte[]>.Error($"\"{path}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<byte[]>.Error($"\"{path}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result<byte[]>.Error($"No permission to read \"{path}\"", ErrorType.PermissionDenied, ex);
        }
        catch (IOException ex)
        {
            return Result<byte[]>.Error($"Failed to read \"{path}\"", ErrorType.FileSystemError, ex);
        }
    }

    internal static Result<Stream> OpenRead(string path)
    {
        try
        {
            return Result<Stream>.Success(new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete));
        }
        catch (FileNotFoundException ex)
        {
            return Result<Stream>.Error($"\"{path}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (DirectoryNotFoundException ex)
        {
            return Result<Stream>.Error($"\"{path}\" not found", ErrorType.FileNotFound, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result<Stream>.Error($"No permission to read \"{path}\"", ErrorType.PermissionDenied, ex);
        }
        catch (IOException ex)
        {
            return Result<Stream>.Error($"Failed to read \"{path}\"", ErrorType.FileSystemError, ex);
        }
    }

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
            return Result<string[]>.Success(Directory.GetDirectories(directory));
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
            return Result<string[]>.Success(Directory.GetFiles(directory, searchPattern, s_anyCasing));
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
