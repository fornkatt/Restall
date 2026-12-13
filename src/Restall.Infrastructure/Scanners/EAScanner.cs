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
using System.Runtime.Versioning;

namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate
// TODO(logging-refactor): just swap the logging implementations
internal sealed partial class EAScanner : IGameScanner
{
    private readonly ILogger<EAScanner> _logger;

    public EAScanner(
        ILogger<EAScanner> logger
    )
    {
        _logger = logger;
    }

    public GameSource Source => GameSource.EAApp;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanEA, cancellationToken);

    private const Game.Platform Platform = Game.Platform.EA;

    private Result<ImmutableArray<ScannedGame>> ScanEA()
    {
        List<ScannedGame> games = [];
        if (OperatingSystem.IsWindows())
            games.AddRange(ScanEALibrary());
        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);
    }


    //TODO: SEPARATE SCANLIBRARY FOR EA, GOG AND UBISOFT. ALSO INCLUDE MANY REGISTRY KEYS THROUGH MANIFEST
    //TODO: ADD PUBLISH KEYS HELPER/MANIFEST TO INCLUDE MANY DIFFERENT REGEDITS
    [SupportedOSPlatform("windows")]
    private List<ScannedGame> ScanEALibrary()
    {
        List<ScannedGame> games = [];
        using var key = GameScanHelper.GetOpenRegistryKey(@"\EA Games");
        if (key is null) return [];

        foreach (var subName in key.GetSubKeyNames())
        {
            try
            {
                using var gameKey = key.OpenSubKey(subName);
                if (gameKey is null) continue;

                var displayName = GameScanHelper.GetRegistryValue(gameKey, "DisplayName") ?? subName;

                if (string.IsNullOrEmpty(displayName))
                {
                    LogEAGameDisplayNameEmpty(subName);
                    continue;
                }

                var installDir = GameScanHelper.NormalizePath(
                    GameScanHelper.GetRegistryValue(gameKey, "Install Dir", "InstallLocation", "InstallDir"));

                if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
                {
                    LogEAInstallDirectoryNotFound(displayName, subName);
                    continue;
                }

                games.Add(new ScannedGame(
                    displayName,
                    installDir,
                    Platform,
                    subName));
            }
            catch (Exception ex)
            {
                LogEAScanFailure(subName, ex);
            }
        }

        return games;
    }
}
