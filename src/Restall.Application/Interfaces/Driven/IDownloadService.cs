// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;

namespace Restall.Application.Interfaces.Driven;

public interface IDownloadService
{
    /// <summary>
    /// Downloads a file from a URL to the specified destination folder, replacing any existing file.
    /// <br/>
    /// <br/>
    /// Doesn't replace the file until the whole download is complete, utilizing a temporary .part file.
    /// <br/>
    /// <para>
    /// Possible ResultErrors:
    /// <br/>
    /// <see cref="ErrorType.PermissionDenied"/>
    /// <br/>
    /// <see cref="ErrorType.FileSystemError"/>
    /// <br/>
    /// <see cref="ErrorType.NetworkTimeout"/>
    /// <br/>
    /// <see cref="ErrorType.DownloadFailed"/>
    /// </para>
    /// </summary>
    Task<Result> DownloadAsync(Uri url, string destinationPath, IProgress<DownloadProgressReport>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the ReShade installer with the given filename to the destination path.
    /// <br/>
    /// <para>
    /// Possible ResultErrors:
    /// <br/>
    /// <see cref="ErrorType.PermissionDenied"/>
    /// <br/>
    /// <see cref="ErrorType.FileSystemError"/>
    /// <br/>
    /// <see cref="ErrorType.NetworkTimeout"/>
    /// <br/>
    /// <see cref="ErrorType.DownloadFailed"/>
    /// </para>
    /// </summary>
    Task<Result> DownloadReShadeAsync(string installerFilename, string destinationPath,
        IProgress<DownloadProgressReport>? progress = null);
}
