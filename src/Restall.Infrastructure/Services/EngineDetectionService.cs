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
using Restall.Infrastructure.Helpers;
using System.Collections.Frozen;

namespace Restall.Infrastructure.Services;

// TODO(logging-refactor): just swap the logging implementations
// TODO: Create local DB to check only new or changed games get inspected.
internal sealed partial class EngineDetectionService : IEngineDetectionService
{
    private static readonly string[] s_unityDataMarkers =
        ["globalgamemanagers", "mainData", "data.unity3d"];

    private static readonly FrozenSet<string> s_uePlatformFolderNames =
        new[] { "Win64", "Win32", "WinGDK" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private const int MaxUnitySearchDepth = 2;
    private const int MaxExeSearchDepth = 4;
    private const int MaxUEBinariesSearchDepth = 5;

    private const string ShippingExeSearchPattern = "*Shipping*.exe";
    private const string ExeSearchPattern = "*.exe";
    private const string EngineFolder = "Engine";
    private const string BinariesFolder = "Binaries";

    private readonly ILogger<EngineDetectionService> _logger;
    private readonly GameManifestCatalog _gameManifestCatalog;

    public EngineDetectionService(
        ILogger<EngineDetectionService> logger,
        GameManifestCatalog gameManifestCatalog)
    {
        _logger = logger;
        _gameManifestCatalog = gameManifestCatalog;

    }

    public Result<GameExecutableInfo> Inspect(ScannedGame scannedGame)
    {
        var searchRoot = scannedGame.ExecutableFolderHint ?? scannedGame.InstallFolder;

        var ueResult = FindUEBinariesFolder(searchRoot);
        if (!ueResult.IsSuccess && ueResult.ErrorType is not ErrorType.DirectoryNotFound)
            return Result<GameExecutableInfo>.Error(ueResult.Message, ueResult.ErrorType, ueResult.Exception);

        var unityResult = FindUnityExeFolder(searchRoot, MaxUnitySearchDepth);
        if (!unityResult.IsSuccess &&
            unityResult.ErrorType is not (ErrorType.FileNotFound or ErrorType.DirectoryNotFound))
            return Result<GameExecutableInfo>.Error(unityResult.Message, unityResult.ErrorType, unityResult.Exception);

        var engine = ueResult.IsSuccess ? Game.Engine.Unreal
            : unityResult.IsSuccess ? Game.Engine.Unity
            : Game.Engine.Unknown;

        if (scannedGame.KnownExecutableFolder is not null)
            return Result<GameExecutableInfo>.Success(new GameExecutableInfo(scannedGame.KnownExecutableFolder,
                engine));

        if (ueResult.IsSuccess)
            return Result<GameExecutableInfo>.Success(new GameExecutableInfo(ueResult.Value!, engine));

        if (unityResult.IsSuccess)
            return Result<GameExecutableInfo>.Success(new GameExecutableInfo(unityResult.Value!, engine));


        var exeFolderResult = FindExeFolder(searchRoot);
        if (!exeFolderResult.IsSuccess)
            return Result<GameExecutableInfo>.Error(exeFolderResult.Message, exeFolderResult.ErrorType,
                exeFolderResult.Exception);

        return Result<GameExecutableInfo>.Success(new GameExecutableInfo(exeFolderResult.Value!, engine));
    }


    private static Result<string> FindUEBinariesFolder(string root)
    {
        var rootSubFoldersResult = FileSystemHelper.GetDirectories(root);
        if (!rootSubFoldersResult.IsSuccess)
            return Result<string>.Error(rootSubFoldersResult.Message, rootSubFoldersResult.ErrorType,
                rootSubFoldersResult.Exception);

        List<string> candidates = [];
        CollectUEBinaries(rootSubFoldersResult.Value!, 0, candidates);

        if (candidates.Count == 0)
            return Result<string>.Error($"No Unreal Binaries folder found under \"{root}\"",
                ErrorType.DirectoryNotFound);

        foreach (var candidate in candidates)
        {
            var shippingExeResult = FileSystemHelper.GetFiles(candidate, ShippingExeSearchPattern);
            if (!shippingExeResult.IsSuccess)
                continue;

            if (shippingExeResult.Value!.Length > 0)
                return Result<string>.Success(candidate);
        }

        return Result<string>.Success(candidates[0]);
    }

    private static void CollectUEBinaries(string[] subFolders, int depth, List<string> results)
    {
        foreach (var sub in subFolders)
        {
            var name = Path.GetFileName(sub);
            if (name.Equals(EngineFolder, StringComparison.OrdinalIgnoreCase))
                continue;

            if (name.Equals(BinariesFolder, StringComparison.OrdinalIgnoreCase))
            {
                CollectUEPlatformFolders(sub, results);
                continue;
            }

            if (depth == MaxUEBinariesSearchDepth)
                continue;

            var subFoldersResult = FileSystemHelper.GetDirectories(sub);
            if (!subFoldersResult.IsSuccess)
                continue;

            CollectUEBinaries(subFoldersResult.Value!, depth + 1, results);
        }
    }

    private Result<string> FindUnityExeFolder(string folder, int maxDepth)
    {
        var exesResult = GetGameExecutables(folder);
        if (!exesResult.IsSuccess)
            return Result<string>.Error(exesResult.Message, exesResult.ErrorType, exesResult.Exception);
        if (exesResult.Value!.Any(IsUnityExecutable))
            return Result<string>.Success(folder);

        if (maxDepth == 0)
            return Result<string>.Error($"No Unity executable found under \"{folder}\"", ErrorType.FileNotFound);

        var subFoldersResult = FileSystemHelper.GetDirectories(folder);
        if (!subFoldersResult.IsSuccess)
            return Result<string>.Error(subFoldersResult.Message, subFoldersResult.ErrorType,
                subFoldersResult.Exception);

        foreach (var sub in subFoldersResult.Value!)
        {
            if (NonGameFilter.NonGame(Path.GetFileName(sub), _gameManifestCatalog.NonGameRules))
                continue;

            var unityResult = FindUnityExeFolder(sub, maxDepth - 1);
            if (unityResult.IsSuccess)
                return unityResult;
        }

        return Result<string>.Error($"No Unity executable found under \"{folder}\"", ErrorType.FileNotFound);
    }

    private Result<string> FindExeFolder(string root)
    {
        var rootExeResult = GetGameExecutables(root);
        if (!rootExeResult.IsSuccess)
            return Result<string>.Error(rootExeResult.Message, rootExeResult.ErrorType, rootExeResult.Exception);
        var subFolders = _gameManifestCatalog.PreferredExeFolderRules.Subfolders;

        foreach (var sub in subFolders)
        {
            var preferredFolder = Path.Combine(root, sub);
            var exeResult = GetGameExecutables(preferredFolder);
            if (!exeResult.IsSuccess)
                continue;

            if (exeResult.Value!.Length > 0)
                return Result<string>.Success(preferredFolder);
        }

        if (rootExeResult.Value!.Length > 0)
            return Result<string>.Success(root);

        var rootSubFoldersResult = FileSystemHelper.GetDirectories(root);
        if (!rootSubFoldersResult.IsSuccess)
            return Result<string>.Error(rootSubFoldersResult.Message, rootSubFoldersResult.ErrorType,
                rootSubFoldersResult.Exception);

        var queue = new Queue<(string path, int depth)>();
        foreach (var sub in rootSubFoldersResult.Value!)
        {
            if (!NonGameFilter.NonGame(Path.GetFileName(sub), _gameManifestCatalog.NonGameRules))
                queue.Enqueue((sub, 1));
        }

        while (queue.Count > 0)
        {
            var (dir, depth) = queue.Dequeue();
            var exeResult = GetGameExecutables(dir);

            if (!exeResult.IsSuccess)
                continue;

            if (exeResult.Value!.Length > 0)
            {
                LogExecutableViaBFSFound(depth, dir);
                return Result<string>.Success(dir);
            }

            if (depth == MaxExeSearchDepth)
                continue;

            var subFolderResult = FileSystemHelper.GetDirectories(dir);
            if (!subFolderResult.IsSuccess)
                continue;

            foreach (var sub in subFolderResult.Value!)
            {
                if (!NonGameFilter.NonGame(Path.GetFileName(sub), _gameManifestCatalog.NonGameRules))
                    queue.Enqueue((sub, depth + 1));
            }
        }

        return Result<string>.Error($"No game executable found under \"{root}\"", ErrorType.FileNotFound);
    }

    private Result<string[]> GetGameExecutables(string folder)
    {
        var filesResult = FileSystemHelper.GetFiles(folder, ExeSearchPattern);
        if (!filesResult.IsSuccess)
            return Result<string[]>.Error(filesResult.Message, filesResult.ErrorType, filesResult.Exception);

        return Result<string[]>.Success([
            .. filesResult.Value!.Where(f =>
                !GameExecutableFilter.NonGameExecutable(
                    Path.GetFileNameWithoutExtension(f),
                    _gameManifestCatalog.NonGameExecutableRules))
        ]);
    }

    private static void CollectUEPlatformFolders(string binariesFolders, List<string> results)
    {
        var platformerResult = FileSystemHelper.GetDirectories(binariesFolders);
        if (!platformerResult.IsSuccess)
            return;

        foreach (var platformFolder in platformerResult.Value!)
        {
            if (!s_uePlatformFolderNames.Contains(Path.GetFileName(platformFolder)))
                continue;
            var exesResult = FileSystemHelper.GetFiles(platformFolder, ExeSearchPattern);
            if (!exesResult.IsSuccess)
                continue;
            if (exesResult.Value!.Length > 0)
                results.Add(platformFolder);
        }
    }

    private static bool IsUnityExecutable(string exePath)
    {
        var dataFolders = Path.Combine(Path.GetDirectoryName(exePath)!,
            Path.GetFileNameWithoutExtension(exePath) + "_Data");
        return s_unityDataMarkers.Any(marker =>
            GameScanHelper.GetPathAvailability(Path.Combine(dataFolders, marker)).Presence is SourcePresence.Found);
    }
}
