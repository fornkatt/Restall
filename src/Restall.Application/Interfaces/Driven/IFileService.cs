// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;

namespace Restall.Application.Interfaces.Driven;

public interface IFileService
{
    /// <summary>
    /// Abstraction of File.Exists.
    /// </summary>
    /// <param name="filePath">The path of the file to check.</param>
    /// <returns></returns>
    bool FileExists(string filePath);

    /// <summary>
    /// Tries to delete a file in the given path.
    /// </summary>
    TestResult<DeleteFileFailure> TryDeleteFile(string filePath, string? verifyOriginalFilename = null);
}

public readonly union DeleteFileFailure(
    DeleteFileFailure.FileNotFound,
    DeleteFileFailure.OriginalFilenameMismatch,
    DeleteFileFailure.PermissionDenied,
    DeleteFileFailure.FileSystemError)
{
    public sealed record FileNotFound;

    public sealed record OriginalFilenameMismatch;

    public sealed record PermissionDenied(Exception Exception);

    public sealed record FileSystemError(Exception Exception);

    public Exception? Exception => this switch
    {
        PermissionDenied(var exception) => exception,
        FileSystemError(var exception) => exception,
        FileNotFound or OriginalFilenameMismatch => null
    };

    public override string ToString() => Value?.GetType().Name ?? "Empty";

    public static Failure<DeleteFileFailure> Failure(DeleteFileFailure reason) => new(reason);
}
