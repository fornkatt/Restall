// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.DependencyInjection;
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

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.ConfigureLogging();

        services.AddSingleton<IUpdateCheckService, UpdateCheckService>();

        services
            .AddSingleton<IVersionCatalog, VersionCatalog>();

        services
            .AddPlatformScanners()
            .AddSingleton<IEngineDetectionService, EngineDetectionService>()
            .AddSingleton<IGameDetectionService, GameDetectionService>()
            .AddSingleton<IModDetectionService, ModDetectionService>()
            .AddSingleton<IGameNativeBinaryReader, GameNativeBinaryReader>();

        services
            .AddSingleton<IGameIconService, GameIconService>()
            .AddSingleton<IGameArtworkService, GameArtworkService>();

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


        return services;
    }

    private static IServiceCollection AddPlatformScanners(this IServiceCollection services) =>
        services
            .AddSingleton(HostFolders.FromEnvironment())
            .AddSingleton(CreateRegistryReader())
            .AddSingleton<ICustomGameFolderStore>(sp =>
                new JsonCustomGameFolderStore(sp.GetRequiredService<IPathService>().GetCustomGameFoldersFilePath()))
            .AddSingleton<ICustomGameFolderProvider>(sp => sp.GetRequiredService<ICustomGameFolderStore>())
            .AddSingleton<IGameScanner, SteamScanner>()
            .AddSingleton<IGameScanner, EpicScanner>()
            .AddSingleton<IGameScanner, GOGScanner>()
            .AddSingleton<IGameScanner, UbisoftScanner>()
            .AddSingleton<IGameScanner, EAScanner>()
            .AddSingleton<IGameScanner, XboxScanner>()
            .AddSingleton<IGameScanner, CustomFolderScanner>()
            .AddSingleton<IGameScanner, HeroicScanner>();


    private static IServiceCollection ConfigureLogging(this IServiceCollection services)
    {
        var pathService = new PathService();
        // TODO(logging-refactor): change to Information once settings page lands
        var logLevelSwitch = new LoggingLevelSwitch(LogEventLevel.Debug);

        SerilogSetup.ReplaceBootstrapLogger(pathService, logLevelSwitch);

        services.AddSingleton<IPathService>(pathService);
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
