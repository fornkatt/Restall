// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Helpers;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Stores;
using Restall.Domain.Entities;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Helpers;
using Restall.Infrastructure.Scanners.Parsers;
using System.Collections.Immutable;



namespace Restall.Infrastructure.Scanners;


internal sealed partial class EpicScanner : IGameScanner
{
    private const string EpicManifestSearchPattern = "*.item";
    private const string EpicFolderName = "Epic";
    private const string LauncherFolderName = "EpicGamesLauncher";
    private const string DataFolderName = "Data";
    private const string ManiFestsFolderName = "Manifests";

    private readonly ILogger<EpicScanner> _logger;
    private readonly HostFolders _hostFolders;
    private readonly GameManifestCatalog _gameManifestCatalog;
    public EpicScanner(
        ILogger<EpicScanner> logger,
        HostFolders hostFolders,
        GameManifestCatalog gameManifestCatalog)
    {
        _logger = logger;
        _hostFolders = hostFolders;
        _gameManifestCatalog = gameManifestCatalog;
    }

    public GameSource Source => GameSource.EpicGamesLauncher;
    public SourceAvailability CheckAvailability() => GameScanHelper.GetPathAvailability(FindManifestsFolder());

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => ScanEpicLibrary(FindManifestsFolder()), cancellationToken);

    private string FindManifestsFolder() =>
        Path.Combine(_hostFolders.ProgramData, EpicFolderName, LauncherFolderName, DataFolderName, ManiFestsFolderName);

    private const Game.Platform Platform = Game.Platform.Epic;

    private Result<ImmutableArray<ScannedGame>> ScanEpicLibrary(string manifestDir)
    {
        List<ScannedGame> games = [];
        var skippedCount = 0;
        var filesResult = FileSystemHelper.GetFiles(manifestDir, EpicManifestSearchPattern);
        if (!filesResult.IsSuccess)
            return Result<ImmutableArray<ScannedGame>>.Error(filesResult.Message, filesResult.ErrorType,
                filesResult.Exception);

        foreach (var file in filesResult.Value!)
        {
            var item = Path.GetFileNameWithoutExtension(file);
            var contentResult = FileSystemHelper.ReadAllText(file);
            if (!contentResult.IsSuccess)
            {
                LogEpicManifestReadFailure(file, contentResult.Exception!);
                skippedCount++;
                continue;
            }

            var manifestResult = EpicManifestParser.ManifestParser(contentResult.Value!);
            if (!manifestResult.IsSuccess)
            {
                LogEpicManifestParseFailure(file, manifestResult.Exception!);
                skippedCount++;
                continue;
            }

            var manifest = manifestResult.Value!;

            if (string.IsNullOrEmpty(manifest.DisplayName))
            {
                LogEpicGameNameNotFound(file);
                skippedCount++;
                continue;
            }

            var installPath = GameScanHelper.NormalizePath(manifest.InstallLocation);

            if (string.IsNullOrEmpty(installPath))
            {
                LogEpicGameInstallPathNotFound(manifest.DisplayName, item);
                skippedCount++;
                continue;
            }

            var installPresence = GameScanHelper.GetPathAvailability(installPath).Presence;
            if (installPresence is SourcePresence.NotFound)
            {
                LogEpicGameInstallFolderNotFound(installPath, manifest.DisplayName, item);
                continue;
            }

            if (installPresence is SourcePresence.AccessDenied)
            {
                skippedCount++;
                continue;
            }

            if (NonGameFilter.NonGame(installPath, _gameManifestCatalog.NonGameRules)) continue;

            games.Add(new ScannedGame(
                manifest.DisplayName,
                installPath,
                Platform,
                manifest.AppName
            ));
        }

        if (skippedCount > 0)
            return Result<ImmutableArray<ScannedGame>>.Partial([.. games],
                warningType: WarningType.GameScanEntriesSkipped);

        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }


}
