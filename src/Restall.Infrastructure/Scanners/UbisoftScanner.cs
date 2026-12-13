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

internal sealed partial class UbisoftScanner : IGameScanner
{
    private readonly ILogger<UbisoftScanner> _logger;

    public UbisoftScanner(
        ILogger<UbisoftScanner> logger
    )
    {
        _logger = logger;
    }

    public GameSource Source => GameSource.UbisoftConnect;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanUbisoft, cancellationToken);

    private const Game.Platform Platform = Game.Platform.Ubisoft;

    private Result<ImmutableArray<ScannedGame>> ScanUbisoft()
    {
        List<ScannedGame> games = [];
        if (OperatingSystem.IsWindows())
            games.AddRange(ScanUbisoftLibrary());
        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);

    }

    [SupportedOSPlatform("windows")]
    private List<ScannedGame> ScanUbisoftLibrary()
    {
        List<ScannedGame> games = [];

        using var key = GameScanHelper.GetOpenRegistryKey(@"\Ubisoft\Launcher\Installs");
        if (key is null) return [];

        foreach (var subName in key.GetSubKeyNames())
        {
            try
            {
                using var gameKey = key.OpenSubKey(subName);
                if (gameKey is null) continue;

                var installDir = GameScanHelper.NormalizePath(
                    GameScanHelper.GetRegistryValue(gameKey, "InstallDir", "Install Dir"));
                var name = GameScanHelper.GetRegistryValue(gameKey, "Name", "DisplayName") ??
                           Path.GetFileName(installDir);

                if (string.IsNullOrEmpty(installDir))
                {
                    LogUbisoftInstallDirectoryNotFound(name ?? "Unknown", subName);
                    continue;
                }

                if (string.IsNullOrEmpty(name))
                {
                    LogUbisoftGameDisplayNameEmpty(subName);
                    continue;
                }

                games.Add(new ScannedGame(
                    name,
                    installDir,
                    Platform,
                    subName));

            }
            catch (Exception ex)
            {
                LogUbisoftScanFailure(subName, ex);
            }
        }

        return games;
    }

}
