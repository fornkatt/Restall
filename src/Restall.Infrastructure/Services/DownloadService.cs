// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.Interfaces.Driven;
using System.Collections.Concurrent;

namespace Restall.Infrastructure.Services;

internal sealed partial class DownloadService : IDownloadService
{
    internal const string HttpClientName = nameof(DownloadService);

    private const string ReShadeDownloadsUrl = "https://reshade.me/downloads/";

    private readonly ConcurrentDictionary<string, SemaphoreSlim> _downloadLocks = new();
    private readonly IHttpClientFactory _clientFactory;
    private readonly ILogger<DownloadService> _logger;

    internal TimeSpan StallTimeout { get; init; } = TimeSpan.FromSeconds(30);

    public DownloadService(
        ILogger<DownloadService> logger,
        IHttpClientFactory clientFactory
    )
    {
        _logger = logger;
        _clientFactory = clientFactory;
    }

    public async Task<Result> DownloadAsync(Uri url, string destinationPath,
        IProgress<DownloadProgressReport>? progress = null, CancellationToken cancellationToken = default)
    {
        var filename = Path.GetFileName(destinationPath);
        var destinationDirectory = Path.GetDirectoryName(destinationPath);

        if (string.IsNullOrWhiteSpace(destinationDirectory))
            throw new ArgumentException("The destination path must include a directory", nameof(destinationPath));

        var tempPath = $"{destinationPath}.{Path.GetRandomFileName()}.part";

        LogFileDownloadStart(filename, destinationDirectory, url.AbsoluteUri);

        try
        {
            Directory.CreateDirectory(destinationDirectory);
            await DownloadToFileAsync(url, tempPath, filename, progress, cancellationToken);
            File.Move(tempPath, destinationPath, overwrite: true);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return Result.Error($"Download of \"{filename}\" from \"{url}\" timed out or stalled",
                ErrorType.NetworkTimeout, ex);
        }
        catch (HttpRequestException ex)
        {
            return Result.Error($"Failed to download \"{filename}\" from \"{url}\" ({(int?)ex.StatusCode})",
                ErrorType.DownloadFailed, ex);
        }
        catch (HttpIOException ex)
        {
            return Result.Error($"The connection to \"{url}\" broke while downloading \"{filename}\"",
                ErrorType.DownloadFailed, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result.Error($"Permission denied while writing \"{destinationPath}\"", ErrorType.PermissionDenied,
                ex);
        }
        catch (IOException ex)
        {
            return Result.Error($"Failed to write \"{destinationPath}\"", ErrorType.FileSystemError, ex);
        }
        finally
        {
            TryDeleteTempFile(tempPath);
        }

        LogFileDownloadSuccess(filename, destinationDirectory);

        return Result.Success();
    }

    public async Task<Result> DownloadReShadeAsync(string installerFilename, string destinationPath,
        IProgress<DownloadProgressReport>? progress = null)
    {
        var downloadUrl = $"{ReShadeDownloadsUrl}{installerFilename}";

        return await DownloadFileAsync(downloadUrl, Path.GetDirectoryName(destinationPath)!,
            Path.GetFileName(destinationPath), progress);
    }

    private async Task DownloadToFileAsync(Uri url, string tempPath, string filename,
        IProgress<DownloadProgressReport>? progress, CancellationToken cancellationToken = default)
    {
        const int bufferSize = 81920;

        using var stallTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stallTimeout.CancelAfter(StallTimeout);
        var httpClient = _clientFactory.CreateClient(HttpClientName);

        using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead,
            stallTimeout.Token);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength;

        await using var contentStream = await response.Content.ReadAsStreamAsync(stallTimeout.Token);
        await using var fileStream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize, useAsync: true);

        var buffer = new byte[bufferSize];
        var lastReportedPercent = int.MinValue;
        long bytesReceived = 0;
        int bytesRead;

        while ((bytesRead = await contentStream.ReadAsync(buffer, stallTimeout.Token)) > 0)
        {
            stallTimeout.CancelAfter(StallTimeout);
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            bytesReceived += bytesRead;

            var percent = totalBytes is > 0
                ? (int)(bytesReceived * 100 / totalBytes.Value)
                : -1;

            if (percent == lastReportedPercent)
                continue;

            progress?.Report(new DownloadProgressReport(filename, percent));
            lastReportedPercent = percent;
        }
    }

    private async Task<Result> DownloadFileAsync(string url, string destinationDirectory, string filename,
        IProgress<DownloadProgressReport>? progress)
    {
        try
        {
            if (!Directory.Exists(destinationDirectory))
                Directory.CreateDirectory(destinationDirectory);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Result.Error("Permission denied creating download directory.", ErrorType.PermissionDenied, ex);
        }
        catch (IOException ex)
        {
            return Result.Error("Failed to create download directory.", ErrorType.FileSystemError, ex);
        }

        var destinationPath = Path.Combine(destinationDirectory, filename);
        var fileLock = _downloadLocks.GetOrAdd(destinationPath, _ =>
            new SemaphoreSlim(1, 1));

        await fileLock.WaitAsync();

        try
        {
            if (File.Exists(destinationPath))
            {
                progress?.Report(new DownloadProgressReport(filename, 100));
                return Result.Success();
            }

            return await PerformDownloadAsync(url, destinationDirectory, destinationPath, filename, progress);
        }
        finally
        {
            fileLock.Release();
            if (fileLock.CurrentCount == 1 && _downloadLocks.TryRemove(destinationPath, out var removed))
                removed.Dispose();
        }
    }

    private async Task<Result> PerformDownloadAsync(string url, string destinationDirectory, string destinationPath,
        string filename,
        IProgress<DownloadProgressReport>? progress)
    {
        try
        {
            LogFileDownloadStart(filename, destinationDirectory, url);

            var httpClient = _clientFactory.CreateClient(HttpClientName);
            using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength;
            await using var contentStream = await response.Content.ReadAsStreamAsync();
            await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write,
                FileShare.None, 8192, true);

            var lastReportedPercent = -1;
            var buffer = new byte[8192];
            long bytesReceived = 0;
            int bytesRead;

            while ((bytesRead = await contentStream.ReadAsync(buffer)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead));
                bytesReceived += bytesRead;

                var percent = totalBytes is > 0
                    ? (int)(bytesReceived * 100 / totalBytes.Value)
                    : -1;

                if (percent != lastReportedPercent)
                {
                    progress?.Report(new DownloadProgressReport(filename, percent));
                    lastReportedPercent = percent;
                }
            }

            LogFileDownloadSuccess(filename, destinationDirectory);

            return Result.Success();
        }
        // TODO: handle mod download failures with cleanups
        catch (TaskCanceledException ex)
        {
            progress?.Report(new DownloadProgressReport(filename, -1));
            return Result.Error($"Download timed out for {filename} from {url}", ErrorType.NetworkTimeout, ex);
        }
        catch (HttpRequestException ex)
        {
            return Result.Error($"Server error downloading {filename}. ({(int?)ex.StatusCode}): {url}",
                ErrorType.DownloadFailed, ex);
        }
        catch (IOException ex)
        {
            return Result.Error($"Disk write failed for {filename}. Disk may be full or path locked.",
                ErrorType.FileSystemError, ex);
        }
        catch (Exception ex)
        {
            return Result.Error($"Failed to download {filename} from {url}", ErrorType.None, ex);
        }
    }

    private void TryDeleteTempFile(string tempPath)
    {
        try
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }
        catch (IOException ex)
        {
            LogTempFileCleanupFailure(tempPath, ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            LogTempFileCleanupFailure(tempPath, ex);
        }
    }
}
