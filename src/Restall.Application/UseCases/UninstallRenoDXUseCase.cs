// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.DTOs.Responses;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Interfaces.Driving;
using Restall.Application.Logging;
using Restall.Application.Services;
using Restall.Domain.Entities;
using System.Diagnostics;

namespace Restall.Application.UseCases;

public sealed class UninstallRenoDXUseCase : IUninstallRenoDXUseCase
{
    private readonly ILogger<UninstallRenoDXUseCase> _logger;
    private readonly IFileService _fileService;
    private readonly GameEntryAssembler _gameEntryAssembler;

    public UninstallRenoDXUseCase(
        ILogger<UninstallRenoDXUseCase> logger,
        IFileService fileService,
        GameEntryAssembler gameEntryAssembler
    )
    {
        _logger = logger;
        _fileService = fileService;
        _gameEntryAssembler = gameEntryAssembler;
    }

    public RenoDXUninstallResponse Execute(Game game)
    {
        UIThreadGuard.AssertNotOnUIThread();

        var gameName = game.Name ?? "Unknown";

        _logger.ModUninstallationStart("RenoDX", gameName,
            game.ExecutablePath ?? "Unknown");

        var path = Path.Combine(game.ExecutablePath!, game.RenoDX!.SelectedName!);

        var deleteResult = _fileService.TryDeleteFile(path, RenoDX.OriginalFilenameStart);

        if (deleteResult is Failure<DeleteFileFailure>(var failure and not DeleteFileFailure.FileNotFound))
        {
            _logger.ModUninstallFailure("RenoDX", gameName, failure.ToString(), failure.Exception);

            return new RenoDXUninstallResponse(false, GetFailureMessage(failure, gameName));
        }

        var wasAlreadyRemoved = deleteResult is Failure<DeleteFileFailure>(DeleteFileFailure.FileNotFound);

        game.RenoDX = null;

        _logger.ModUninstallationComplete("RenoDX", gameName);

        return new RenoDXUninstallResponse(true, GetSuccessMessage(wasAlreadyRemoved),
            _gameEntryAssembler.Assemble(game));
    }

    private static string GetFailureMessage(DeleteFileFailure failure, string gameName) => failure switch
    {
        DeleteFileFailure.PermissionDenied =>
            $"Permission denied uninstalling RenoDX from {gameName}. Check your app permissions and try again.",
        DeleteFileFailure.FileSystemError => $"Failed to uninstall RenoDX from {gameName}. " +
                                             $"The disk may be full or the file may be locked (is the game running?).",
        DeleteFileFailure.OriginalFilenameMismatch =>
            $"The file in {gameName}'s folder is not a RenoDX file, so Restall left it alone.",
        DeleteFileFailure.FileNotFound => throw new UnreachableException("FileNotFound counts as uninstalled")
    };

    private static string GetSuccessMessage(bool wasAlreadyRemoved) => wasAlreadyRemoved switch
    {
        true => "RenoDX could not be found at the expected location so we cleared it from the game.\n" +
                "If you believe this was an error, please perform a rescan.",
        false => "Successfully uninstalled RenoDX!"
    };
}
