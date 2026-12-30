// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Services;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Interfaces;
using Restall.Infrastructure.Scanners;
using Restall.Infrastructure.Services;
using Restall.Infrastructure.Startup;
using Restall.Infrastructure.Stores;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using System.Net;


namespace Restall.Infrastructure.Extensions;

public static class InfrastructureServiceCollectionExtensions
{
    private static readonly TimeSpan s_requestTimeout = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        string logsDirectory,
        string cacheDirectory,
        string settingsDirectory,
        string legacySettingsDirectory,
        string userProfile,
        string programData,
        string roamingAppData,
        string restallDataBaseUrl)
    {
        services.ConfigureLogging(logsDirectory);

        services.AddSingleton<IUpdateCheckService, UpdateCheckService>();

        services
            .AddSingleton<IVersionCatalog, VersionCatalog>();

        services
            .AddPlatformScanners(settingsDirectory, legacySettingsDirectory, userProfile, programData, roamingAppData)
            .AddSingleton<IEngineDetectionService, EngineDetectionService>()
            .AddSingleton<IModDetectionService, ModDetectionService>()
            .AddSingleton<IGameNativeBinaryReader, GameNativeBinaryReader>();

        services
            .AddSingleton<IGameIconService, GameIconService>()
            .AddSingleton<IGameArtworkService>(sp => new GameArtworkService(
                sp.GetRequiredService<IGameCoverService>(),
                sp.GetRequiredService<IGameIconService>(),
                sp.GetRequiredService<ILogger<GameArtworkService>>(),
                cacheDirectory));

        services
            .AddSingleton<IModInstallService, ModInstallService>()
            .AddSingleton<IFileExtractionService, FileExtractionService>()
            .AddSingleton<IFileService, FileService>()
            .AddSingleton<IWebLinkLauncher, WebLinkLauncher>();

        services.AddHttpClient(ParseService.HttpClientName, ConfigureUserAgentAndTimeout)
            .ConfigurePrimaryHttpMessageHandler(CreateDecompressingHandler);
        services.AddSingleton<IParseService, ParseService>();

        services.AddHttpClient(RenoDXModSourceService.HttpClientName, ConfigureUserAgentAndTimeout)
            .ConfigurePrimaryHttpMessageHandler(CreateDecompressingHandler);
        services.AddSingleton<IRenoDXModSourceService, RenoDXModSourceService>();

        services.AddHttpClient(DownloadService.HttpClientName, ConfigureUserAgentAndTimeout);
        services.AddSingleton<IDownloadService, DownloadService>();

        services.AddHttpClient(GameCoverService.HttpClientName, ConfigureUserAgentAndTimeout)
            .ConfigurePrimaryHttpMessageHandler(CreateDecompressingHandler);
        services.AddSingleton<IGameCoverService, GameCoverService>();

        services.AddSingleton(new RestallDataUrls(restallDataBaseUrl));
        services.AddHttpClient(GameManifestSourceService.HttpClientName, ConfigureUserAgentAndTimeout)
            .ConfigurePrimaryHttpMessageHandler(CreateDecompressingHandler);
        services.AddSingleton<IGameManifestSourceService, GameManifestSourceService>();

        return services;
    }

    private static IServiceCollection AddPlatformScanners(this IServiceCollection services,
        string settingsDirectory, string legacySettingsDirectory,
        string userProfile, string programData, string roamingAppData) =>
        services
            .AddSingleton(new HostFolders(userProfile, programData, roamingAppData))
            .AddSingleton(CreateRegistryReader())
            .AddSingleton<ICustomGameFolderStore>(sp =>
                new JsonCustomGameFolderStore(
                    sp.GetRequiredService<ILogger<JsonCustomGameFolderStore>>(),
                    settingsDirectory,
                    legacySettingsDirectory))
            .AddSingleton<ICustomGameFolderProvider>(sp => sp.GetRequiredService<ICustomGameFolderStore>())
            .AddSingleton<IGameScanner, SteamScanner>()
            .AddSingleton<IGameScanner, EpicScanner>()
            .AddSingleton<IGameScanner, GOGScanner>()
            .AddSingleton<IGameScanner, UbisoftScanner>()
            .AddSingleton<IGameScanner, EAScanner>()
            .AddSingleton<IGameScanner, XboxScanner>()
            .AddSingleton<IGameScanner, CustomFolderScanner>()
            .AddSingleton<IGameScanner, HeroicScanner>();


    private static IServiceCollection ConfigureLogging(this IServiceCollection services, string logsDirectory)
    {
        // TODO(logging-refactor): change to Information once settings page lands
        var logLevelSwitch = new LoggingLevelSwitch(LogEventLevel.Debug);

        SerilogSetup.ReplaceBootstrapLogger(logsDirectory, logLevelSwitch);

        services.AddSingleton(logLevelSwitch);
        services.AddLogging(b => b.AddSerilog(dispose: false));

        return services;
    }

    private static void ConfigureUserAgentAndTimeout(HttpClient client)
    {
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Restall");
        client.Timeout = s_requestTimeout;
    }

    private static IRegistryReader CreateRegistryReader() =>
        OperatingSystem.IsWindows()
            ? new WindowsRegistryReader()
            : new EmptyRegistryReader();

    private static HttpMessageHandler CreateDecompressingHandler() =>
        OperatingSystem.IsWindows()
            ? new WinHttpHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate }
            : new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate |
                                         DecompressionMethods.Brotli
            };
}
