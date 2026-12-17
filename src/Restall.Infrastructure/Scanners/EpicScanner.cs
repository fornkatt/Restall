// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using Restall.Infrastructure.Helpers;
using System.Collections.Immutable;
using System.Text.Json;


namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
internal sealed partial class EpicScanner : IGameScanner
{
    private const string EpicManifestPrefix = "*.item";
    private readonly ILogger<EpicScanner> _logger;
    private readonly IPathService _pathService;

    public EpicScanner(
        ILogger<EpicScanner> logger,
        IPathService pathService)
    {
        _logger = logger;
        _pathService = pathService;
    }


    public GameSource Source => GameSource.EpicGamesLauncher;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanEpic, cancellationToken);


    private const Game.Platform Platform = Game.Platform.Epic;

    private Result<ImmutableArray<ScannedGame>> ScanEpic()
    {
        List<ScannedGame> games = [];
        var epicInstalledPath = _pathService.GetEpicInstallPath();
        if (OperatingSystem.IsWindows() && Directory.Exists(epicInstalledPath))
            games.AddRange(ScanEpicLibrary(epicInstalledPath));


        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }

    private List<ScannedGame> ScanEpicLibrary(string manifestDir)
    {
        List<ScannedGame> games = [];

        foreach (var file in Directory.GetFiles(manifestDir, "*.item"))
        {
            var item = Path.GetFileNameWithoutExtension(file);

            try
            {
                var json = File.ReadAllText(file);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var name = GameScanHelper.ReadJsonString(root, "DisplayName");
                var rootPath = GameScanHelper.ReadJsonString(root, "InstallLocation");
                var appName = GameScanHelper.ReadJsonString(root, "AppName");


                if (string.IsNullOrEmpty(name))
                {
                    LogEpicGameNameNotFound(file, item);
                    continue;
                }

                var installPath = GameScanHelper.NormalizePath(rootPath);

                if (string.IsNullOrEmpty(installPath))
                {
                    LogEpicGameInstallPathNotFound(name, item);
                    continue;
                }

                if (!Directory.Exists(installPath))
                {
                    LogEpicGameInstallFolderNotFound(installPath, name, item);
                    continue;
                }

                if (GameScanHelper.NonGame(installPath)) continue;

                games.Add(new ScannedGame(
                    name,
                    installPath,
                    Platform,
                    appName
                ));
            }
            catch (Exception ex)
            {
                LogEpicManifestScanFailure(file, ex);
            }
        }

        return games;
    }
}
