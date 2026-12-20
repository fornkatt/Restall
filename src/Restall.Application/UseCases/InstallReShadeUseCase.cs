// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.DTOs.Responses;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Interfaces.Driving;
using Restall.Application.Logging;
using Restall.Application.Services;
using Restall.Application.UseCases.Requests;
using Restall.Domain.Entities;
using System.Diagnostics;

namespace Restall.Application.UseCases;

public sealed class InstallReShadeUseCase : IInstallReShadeUseCase
{
    private const string ReShadeFolderName = "ReShade";

    private readonly ILogger<InstallReShadeUseCase> _logger;
    private readonly IDownloadService _downloadService;
    private readonly IFileExtractionService _fileExtractionService;
    private readonly IModInstallService _modInstallService;
    private readonly IFileService _fileService;
    private readonly GameEntryAssembler _gameEntryAssembler;
    private readonly string _extractionCacheDirectory;
    private readonly string _installerCacheDirectory;

    public InstallReShadeUseCase(
        ILogger<InstallReShadeUseCase> logger,
        IDownloadService downloadService,
        IFileExtractionService fileExtractionService,
        IModInstallService modInstallService,
        IFileService fileService,
        GameEntryAssembler gameEntryAssembler,
        string cacheDirectory,
        string downloadCacheDirectory
    )
    {
        _logger = logger;
        _downloadService = downloadService;
        _fileExtractionService = fileExtractionService;
        _modInstallService = modInstallService;
        _fileService = fileService;
        _gameEntryAssembler = gameEntryAssembler;
        _extractionCacheDirectory = Path.Combine(cacheDirectory, ReShadeFolderName);
        _installerCacheDirectory = Path.Combine(downloadCacheDirectory, ReShadeFolderName);
    }

    public async Task<ModOperationResponse> ExecuteAsync(InstallReShadeRequest request,
        IProgress<DownloadProgressReport>? progress = null)
    {
        UIThreadGuard.AssertNotOnUIThread();

        _logger.ModInstallationStart("ReShade", request.SelectedFilename, request.Arch,
            request.Game.Name ?? "Unknown", request.Game.ExecutablePath ?? "Unknown");

        var reShade = new ReShade
        {
            BranchName = request.Branch,
            Arch = request.Arch,
            Version = request.Version,
            SelectedFilename = request.SelectedFilename
        };

        var extractionDirectory = GetExtractionDirectory(request.Branch, request.Version);
        var extractedFilePath = Path.Combine(extractionDirectory, reShade.OriginalFileName);

        if (!File.Exists(extractedFilePath))
        {
            var installerFilename = ReShade.GetInstallerFilename(request.Version);
            var installerPath = GetInstallerPath(request.Branch, installerFilename);
            var downloadResult = await EnsureDownloadedAsync(installerFilename, installerPath, progress);

            if (!downloadResult.IsSuccess)
            {
                var userMessage = downloadResult.ErrorType switch
                {
                    ErrorType.PermissionDenied => "Permission denied downloading the ReShade installer to cache. " +
                                                  "Please ensure your have read/write access to" +
                                                  " the appropriate directories and try again.",
                    ErrorType.FileSystemError =>
                        "Something went wrong writing cache directories or downloading files to cache. " +
                        "Please ensure the destination is not in use and the disk is not full and try again.",
                    ErrorType.DownloadFailed =>
                        "Could not download ReShade installer." +
                        " The server may be unavailable or the file may no longer exist.",
                    ErrorType.NetworkTimeout =>
                        "Connection timed out while downloading ReShade installer." +
                        " Please check your internet connection and try again.",
                    _ => "Failed to download ReShade installer. Check logs for details."
                };

                _logger.ModDownloadFailure("ReShade", installerPath, downloadResult.Message, downloadResult.Exception);

                return new ModOperationResponse(false, request.Game, userMessage);
            }

            var extractionResult = _fileExtractionService.ExtractFiles(installerPath, [reShade.OriginalFileName],
                extractionDirectory);

            if (!extractionResult.IsSuccess)
            {
                var userMessage = extractionResult.ErrorType switch
                {
                    ErrorType.ToolNotFound => OperatingSystem.IsLinux()
                        ? "bsdtar not found. Please install libarchive-tools and try again."
                        : "tar not found. Ensure it is available on your system.",
                    ErrorType.PermissionDenied =>
                        "Permission denied extracting the ReShade installer files to cache. " +
                        "Please ensure your have read/write access to the appropriate directories and try again.",
                    ErrorType.FileSystemError => "Something went wrong writing cache directories or files to cache. " +
                                                 "Please ensure the destination is not in use and the disk is" +
                                                 " not full and try again.",
                    ErrorType.ProcessStartFailed => "Extraction process failed to start. " +
                                                    "The binary may be corrupt or missing execute permissions." +
                                                    " Check logs for more details.",
                    ErrorType.ExtractionFailed => "File extraction failed. " +
                                                  "Please ensure the files are not in use and there's enough" +
                                                  " disk space available and try again.",
                    _ => "An unexpected error occured during file extraction. Check logs for more details."
                };

                _logger.ModExtractionFailure("ReShade", extractionDirectory, extractionResult.Message,
                    extractionResult.Exception);

                return new ModOperationResponse(false, request.Game, userMessage);
            }
        }

        if (request.Game.ReShade is { } existingReShade)
        {
            var deleteResult =
                _fileService.TryDeleteFile(Path.Combine(request.Game.ExecutablePath!,
                    existingReShade.SelectedFilename));

            if (deleteResult is Failure<DeleteFileFailure>(var failure))
            {
                var userMessage = failure switch
                {
                    DeleteFileFailure.PermissionDenied =>
                        "Permission denied deleting existing ReShade file. " +
                        "Please ensure you have write access to the game directory and try again.",
                    DeleteFileFailure.FileSystemError =>
                        "Something went wrong uninstalling an existing ReShade file. " +
                        "Please ensure the file is not in use and the disk is not full and try again.",
                    DeleteFileFailure.FileNotFound =>
                        "File not found at expected location. It might have been moved or deleted. " +
                        "Please perform a full rescan.",
                    DeleteFileFailure.OriginalFilenameMismatch =>
                        throw new UnreachableException("No original filename is verified for ReShade")
                };

                _logger.ExistingModFileDeletionFailure("ReShade", request.Game.Name ?? "Unknown",
                    failure.ToString(), failure.Exception);

                return new ModOperationResponse(false, request.Game, userMessage);
            }
        }

        var result = await _modInstallService.InstallModAsync(request.Game, reShade, extractedFilePath);

        if (!result.IsSuccess)
        {
            var userMessage = result.ErrorType switch
            {
                ErrorType.PermissionDenied =>
                    "Permission denied installing ReShade to the game directory. " +
                    "Please ensure your have read/write access to the appropriate directories and try again.",
                ErrorType.FileSystemError =>
                    "Something went wrong writing ReShade files to the game folder. " +
                    "Please ensure the destination is not in use and the disk is not full and try again.",
                _ => "Failed to install ReShade. Check logs for details."
            };

            _logger.ModInstallationFailure("ReShade", request.Game.Name ?? "Unknown", result.Message,
                result.Exception);

            return new ModOperationResponse(false, request.Game, userMessage);
        }

        _logger.ModInstallationComplete("ReShade", reShade.SelectedFilename, reShade.Arch,
            request.Game.Name ?? "Unknown");

        return new ModOperationResponse(true, result.Value!,
            $"Successfully installed ReShade as {reShade.SelectedFilename}!",
            GameEntry: _gameEntryAssembler.Assemble(result.Value!));
    }

    private async Task<Result> EnsureDownloadedAsync(string installerFilename, string installerPath,
        IProgress<DownloadProgressReport>? progress)
    {
        if (File.Exists(installerPath))
            return Result.Success();

        return await _downloadService.DownloadReShadeAsync(installerFilename, installerPath, progress);
    }

    private string GetExtractionDirectory(ReShade.Branch branch, string version) =>
        Path.Combine(_extractionCacheDirectory, branch.ToString(), version);

    private string GetInstallerPath(ReShade.Branch branch, string installerFilename) =>
        Path.Combine(_installerCacheDirectory, branch.ToString(), installerFilename);
}
