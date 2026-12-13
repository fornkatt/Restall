// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.GameScanDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Domain.Entities;
using System.Collections.Immutable;
using System.Xml.Linq;

namespace Restall.Infrastructure.Scanners;

// TODO: surface Result/Result<T> in applicable methods. Use ErrorType, log at call-site if appropriate

internal sealed partial class XboxScanner : IGameScanner
{
    private readonly ILogger<XboxScanner> _logger;

    public XboxScanner(
        ILogger<XboxScanner> logger
    )
    {
        _logger = logger;
    }

    public GameSource Source => GameSource.XboxApp;
    public SourceAvailability CheckAvailability() => SourceAvailability.Found();

    public Task<Result<ImmutableArray<ScannedGame>>> ScanAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ScanXbox, cancellationToken);

    private const Game.Platform Platform = Game.Platform.Xbox;

    private Result<ImmutableArray<ScannedGame>> ScanXbox()
    {
        List<ScannedGame> games = [];

        foreach (var xboxPath in GetXboxInstallPaths())
            games.AddRange(ScanXboxLibrary(xboxPath));
        return Result<ImmutableArray<ScannedGame>>.Success([.. games]);

    }

    private List<ScannedGame> ScanXboxLibrary(string installPath)
    {
        List<ScannedGame> games = [];

        foreach (var gameDir in Directory.EnumerateDirectories(installPath))
        {
            var subDir = Path.GetFileName(gameDir);

            try
            {
                var contentDir = Path.Combine(gameDir, "Content");

                if (!Directory.Exists(contentDir))
                {
                    LogXboxContentDirNotFound(subDir, gameDir);
                    continue;
                }

                var configPath = Path.Combine(gameDir, "Content", "MicrosoftGame.config");

                if (!File.Exists(configPath))
                {
                    LogXboxGameConfigNotFound(subDir, configPath);
                    continue;
                }

                var (name, storeId, iconFile) = ParseMicrosoftGameConfig(configPath);
                var resolvedName = name ?? Path.GetFileName(gameDir);

                if (string.IsNullOrWhiteSpace(resolvedName))
                {
                    LogXboxGameNameNotFound(gameDir);
                    continue;
                }

                var iconPath = iconFile is not null ? Path.Combine(gameDir, "Content", iconFile) : null;

                games.Add(new ScannedGame(
                    resolvedName,
                    gameDir,
                    Platform,
                    storeId,
                    ExecutableHint: contentDir));
            }
            catch (Exception ex)
            {
                LogXboxScanFailure(gameDir, ex);
            }
        }

        return games;
    }


    private static (string? name, string? storeId, string? iconFile) ParseMicrosoftGameConfig(string configPath)
    {
        var document = XDocument.Load(configPath);
        var nameSpace = document.Root?.Name.Namespace ?? XNamespace.None;
        var shellVisuals = document.Root?.Element(nameSpace + "ShellVisuals");

        var name = shellVisuals?.Attribute("DefaultDisplayName")?.Value;
        var iconFile = shellVisuals?.Attribute("Square44x44Logo")?.Value;

        var storeId = document.Root?.Element(nameSpace + "StoreId")?.Value;

        return (name, storeId, iconFile);
    }

    private static List<string> GetXboxInstallPaths() =>
        DriveInfo.GetDrives()
            .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
            .Select(d => Path.Combine(d.RootDirectory.FullName, "XboxGames"))
            .Where(Directory.Exists).ToList();

}
