// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.DTOs.Requests;
using Restall.Application.DTOs.Responses;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Interfaces.Driving;
using Restall.Application.Logging;
using Restall.Application.Services;
using Restall.Application.Stores;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using System.Diagnostics;

namespace Restall.Application.UseCases;

// TODO: might be able to lean more into Result overall in this file
public sealed partial class InstallRenoDXUseCase : IInstallRenoDXUseCase
{
    private const string RenoDXFolderName = "RenoDX";

    private readonly ILogger<InstallRenoDXUseCase> _logger;
    private readonly IDownloadService _downloadService;
    private readonly IModInstallService _modInstallService;
    private readonly IModDetectionService _modDetectionService;
    private readonly IFileService _fileService;
    private readonly RenoDXCatalog _renoDXCatalog;
    private readonly GameEntryAssembler _gameEntryAssembler;
    private readonly string _addonCacheDirectory;

    public InstallRenoDXUseCase(
        ILogger<InstallRenoDXUseCase> logger,
        IDownloadService downloadService,
        IModInstallService modInstallService,
        IModDetectionService modDetectionService,
        IFileService fileService,
        RenoDXCatalog renoDXCatalog,
        GameEntryAssembler gameEntryAssembler,
        string downloadCacheDirectory
    )
    {
        _logger = logger;
        _downloadService = downloadService;
        _modInstallService = modInstallService;
        _modDetectionService = modDetectionService;
        _fileService = fileService;
        _renoDXCatalog = renoDXCatalog;
        _gameEntryAssembler = gameEntryAssembler;
        _addonCacheDirectory = Path.Combine(downloadCacheDirectory, RenoDXFolderName);
    }

    public async Task<RenoDXInstallResponse> ExecuteAsync(RenoDXInstallRequest request,
        IProgress<DownloadProgressReport>? progress = null)
    {
        UIThreadGuard.AssertNotOnUIThread();

        var game = request.Game;
        var gameName = game.Name ?? "Unknown";
        var availability = ResolveAvailability(game, request.Architecture);

        if (availability.DownloadOptions is not { } downloadOptions)
        {
            LogRenoDXDownloadNotFound(gameName);
            return new RenoDXInstallResponse(false, GetNoDownloadMessage(availability.ManualSource));
        }

        if (GetDownloadSource(downloadOptions, request) is not { } downloadSource)
        {
            LogRenoDXReleaseNotFound(request.Branch, request.NightlyVersion, gameName);
            return new RenoDXInstallResponse(false, GetReleaseUnavailableMessage(request));
        }

        var filename = downloadOptions.Filename;

        _logger.ModInstallationStart("RenoDX", filename,
            request.Architecture, gameName,
            game.ExecutablePath ?? "Unknown");

        var isCached = downloadSource.CanReuseCachedFile && _fileService.FileExists(downloadSource.DestinationPath);

        if (!isCached)
        {
            var downloadResult = await _downloadService.DownloadAsync(downloadSource.Url,
                downloadSource.DestinationPath, progress);

            if (!downloadResult.IsSuccess)
            {
                _logger.ModDownloadFailure("RenoDX", downloadSource.DestinationPath,
                    downloadResult.Message, downloadResult.Exception);

                return new RenoDXInstallResponse(false,
                    GetFailureMessage(downloadResult.ErrorType, "download", filename));
            }
        }

        var renoDXVersion = _modDetectionService.GetRenoDXFileVersion(downloadSource.DestinationPath);

        if (!renoDXVersion.IsSuccess)
            LogRenoDXVersionReadFailure(filename, gameName, renoDXVersion.Message,
                renoDXVersion.Exception);

        var renoDX = new RenoDX
        {
            SelectedName = downloadOptions.IsInstalledFile ? game.RenoDX?.SelectedName ?? filename : filename,
            OriginalName = filename,
            BranchName = request.Branch,
            Arch = request.Architecture,
            Version = renoDXVersion.Value
        };

        var isReplacingInstalledFile = game.RenoDX is not null;

        if (game.RenoDX is { } installedRenoDX)
        {
            var installedFilename = installedRenoDX.SelectedName ?? filename;
            var deleteResult = _fileService.TryDeleteFile(Path.Combine(game.ExecutablePath!,
                installedFilename), RenoDX.OriginalFilenameStart);

            if (deleteResult is Failure<DeleteFileFailure>(var failure and not DeleteFileFailure.FileNotFound))
            {
                _logger.ExistingModFileDeletionFailure("RenoDX", gameName, failure.ToString(), failure.Exception);

                return new RenoDXInstallResponse(false, GetRemoveFailureMessage(failure, installedFilename));
            }
        }

        var installResult = await _modInstallService.InstallModAsync(game, renoDX, downloadSource.DestinationPath);

        if (!installResult.IsSuccess)
        {
            _logger.ModInstallationFailure("RenoDX", gameName, installResult.Message,
                installResult.Exception);

            if (!isReplacingInstalledFile)
                return new RenoDXInstallResponse(false,
                    GetFailureMessage(installResult.ErrorType, "install", filename));

            game.RenoDX = null;

            return new RenoDXInstallResponse(false,
                GetFailureAfterRemovalMessage(installResult.ErrorType, filename), _gameEntryAssembler.Assemble(game));
        }

        _logger.ModInstallationComplete("RenoDX", filename, renoDX.Arch, gameName);

        return new RenoDXInstallResponse(true,
            GetSuccessMessage(filename, renoDX.Version), _gameEntryAssembler.Assemble(game));
    }

    private RenoDXAvailability ResolveAvailability(Game game, Architecture architecture)
    {
        var renoDXModDatabase = _renoDXCatalog.ModDatabase;
        var match = RenoDXModMatcher.Match(game.Name, renoDXModDatabase);

        return RenoDXAvailabilityResolver.Resolve(game.RenoDX, game.HasReShade, game.EngineName, architecture, match,
            renoDXModDatabase.IsGameModListLoaded, _renoDXCatalog.Snapshot, _renoDXCatalog.Nightlies);
    }

    private DownloadSource? GetDownloadSource(RenoDXDownloadOptions downloadOptions, RenoDXInstallRequest request) =>
        request.Branch switch
        {
            RenoDX.Branch.Snapshot when downloadOptions.Snapshot is { } snapshot => new DownloadSource(
                snapshot.GetDownloadUrl(downloadOptions.Filename),
                GetSnapshotDownloadPath(snapshot.Version, downloadOptions.Filename),
                true),
            RenoDX.Branch.Nightly when GetRequestedNightly(downloadOptions, request.NightlyVersion) is { } nightly =>
                new DownloadSource(
                    nightly.GetDownloadUrl(downloadOptions.Filename),
                    GetNightlyDownloadPath(nightly.Version, downloadOptions.Filename),
                    true),
            RenoDX.Branch.Direct when downloadOptions.DirectUrl is { } directUrl => new DownloadSource(
                directUrl,
                GetDirectDownloadPath(downloadOptions.Filename),
                false),
            _ => null
        };

    private string GetSnapshotDownloadPath(string snapshotVersion, string addonFilename) =>
        Path.Combine(_addonCacheDirectory, nameof(RenoDX.Branch.Snapshot), snapshotVersion, addonFilename);

    private string GetNightlyDownloadPath(string nightlyVersion, string addonFilename) =>
        Path.Combine(_addonCacheDirectory, nameof(RenoDX.Branch.Nightly), nightlyVersion, addonFilename);

    private string GetDirectDownloadPath(string addonFilename) =>
        Path.Combine(_addonCacheDirectory, nameof(RenoDX.Branch.Direct), addonFilename);

    private static RenoDXTagInfo? GetRequestedNightly(RenoDXDownloadOptions downloadOptions, string? nightlyVersion) =>
        nightlyVersion is null ? downloadOptions.LatestNightly : downloadOptions.GetNightly(nightlyVersion);

    private static string GetNoDownloadMessage(RenoDXModLink? manualSource) => manualSource switch
    {
        not null =>
            $"Restall is not able to download this game's RenoDX mod. Get it from {manualSource.Label} instead.",
        null => "There's no RenoDX download for this game."
    };

    private static string GetReleaseUnavailableMessage(RenoDXInstallRequest request) => request.Branch switch
    {
        RenoDX.Branch.Nightly when request.NightlyVersion is { } nightlyVersion =>
            $"Nightly {nightlyVersion} doesn't include this game's RenoDX mod file. " +
            $"Pick another Nightly and try again.",
        _ => $"This game's RenoDX mod file is not available for branch {request.Branch}."
    };

    private static string GetFailureMessage(ErrorType errorType, string action, string filename) =>
        $"Couldn't {action} {filename}. " + errorType switch
        {
            ErrorType.PermissionDenied => "Restall doesn't have permission to change files in that location. " +
                                          "Check your permissions and try again.",
            ErrorType.FileSystemError => "The disk may be full or the file may be in use (is the game running?).",
            ErrorType.NetworkTimeout => "The connection timed out. Check your internet connection and try again.",
            ErrorType.DownloadFailed => "The server may be unavailable or the file may no longer exist.",
            _ => "Check the log for details."
        };

    private static string GetRemoveFailureMessage(DeleteFileFailure failure, string filename) => failure switch
    {
        DeleteFileFailure.PermissionDenied => GetFailureMessage(ErrorType.PermissionDenied, "remove", filename),
        DeleteFileFailure.FileSystemError => GetFailureMessage(ErrorType.FileSystemError, "remove", filename),
        DeleteFileFailure.OriginalFilenameMismatch =>
            $"Couldn't remove {filename}. It is not a RenoDX file, so Restall left it alone.",
        DeleteFileFailure.FileNotFound => throw new UnreachableException("FileNotFound counts as already removed")
    };

    private static string GetFailureAfterRemovalMessage(ErrorType errorType, string filename) =>
        GetFailureMessage(errorType, "install", filename) +
        "\n\nThe old RenoDX file is no longer in the game folder, so this game will now show RenoDX as not installed.";

    private static string GetSuccessMessage(string filename, string? version) => version switch
    {
        null =>
            $"Successfully installed {filename} but version could not be read so it might not appear in the UI.\n\n" +
            $"Check the logs for details.",
        _ => $"Successfully installed {filename} with version {version}."
    };

    private sealed record DownloadSource(Uri Url, string DestinationPath, bool CanReuseCachedFile);
}
