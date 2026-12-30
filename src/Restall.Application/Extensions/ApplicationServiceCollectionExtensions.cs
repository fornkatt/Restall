// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Restall.Application.Facades;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Interfaces.Driving;
using Restall.Application.Services;
using Restall.Application.Stores;
using Restall.Application.UseCases;

namespace Restall.Application.Extensions;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        string cacheDirectory,
        string downloadCacheDirectory) =>
        services
            .AddSingleton<IModManagementFacade, ModManagementFacade>()
            .AddSingleton<IInstallReShadeUseCase>(sp => new InstallReShadeUseCase(
                sp.GetRequiredService<ILogger<InstallReShadeUseCase>>(),
                sp.GetRequiredService<IDownloadService>(),
                sp.GetRequiredService<IFileExtractionService>(),
                sp.GetRequiredService<IModInstallService>(),
                sp.GetRequiredService<IFileService>(),
                sp.GetRequiredService<GameEntryAssembler>(),
                cacheDirectory,
                downloadCacheDirectory))
            .AddSingleton<IUninstallReShadeUseCase, UninstallReShadeUseCase>()
            .AddSingleton<IInstallRenoDXUseCase>(sp => new InstallRenoDXUseCase(
                sp.GetRequiredService<ILogger<InstallRenoDXUseCase>>(),
                sp.GetRequiredService<IDownloadService>(),
                sp.GetRequiredService<IModInstallService>(),
                sp.GetRequiredService<IModDetectionService>(),
                sp.GetRequiredService<IFileService>(),
                sp.GetRequiredService<RenoDXCatalog>(),
                sp.GetRequiredService<GameEntryAssembler>(),
                downloadCacheDirectory))
            .AddSingleton<IUninstallRenoDXUseCase, UninstallRenoDXUseCase>()
            .AddSingleton<IGameRefreshUseCase, GameRefreshUseCase>()
            .AddSingleton<IFullLibraryRefreshUseCase, FullLibraryRefreshUseCase>()
            .AddSingleton<IOpenWebLinkUseCase, OpenWebLinkUseCase>()
            .AddSingleton<RenoDXModDatabaseBuilder>()
            .AddSingleton<RenoDXCatalog>()
            .AddSingleton<GameManifestCatalog>()
            .AddSingleton<GameEntryAssembler>()
            .AddSingleton<GameScannerOrchestrator>()
            .AddSingleton<GameManifestLoader>()
            .AddSingleton<GameNativeBinaryInspector>();
}
