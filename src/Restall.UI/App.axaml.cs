// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

/*
    Restall — ReShade and HDR mod manager
    Copyright (C) 2026  Johan Lager & Kristofer Sell & Filip Klaic

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program.  If not, see <https://www.gnu.org/licenses/>.
    Contact us on our GitHub repository:  https://github.com/fornkatt/Restall
*/

using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;
using Restall.Application.Extensions;
using Restall.Infrastructure.Extensions;
using Restall.Infrastructure.Startup;
using Restall.UI.ErrorHandling;
using Restall.UI.Extensions;
using Restall.UI.ViewModels;
using Restall.UI.Views;
using Serilog;
using System;
using System.IO;

namespace Restall.UI;

public class App : Avalonia.Application
{
    private const string AppFolderName = "Restall";
    private const string LogsFolderName = "Logs";
    private const string CacheFolderName = "Cache";
    private const string DownloadsFolderName = "Downloads";

    private const string RestallDataBaseUrl = "https://raw.githubusercontent.com/fornkatt/Restall-Data/main/";

    private static readonly string s_settingsDirectory = GetAppDirectory(Environment.SpecialFolder.ApplicationData);

    private static readonly string s_localDataDirectory =
        GetAppDirectory(Environment.SpecialFolder.LocalApplicationData);
    private static readonly string s_userProfile = GetBaseDirectory(Environment.SpecialFolder.UserProfile);

    private static readonly string s_programData = GetBaseDirectory(Environment.SpecialFolder.CommonApplicationData);

    private static readonly string s_roamingAppData = GetBaseDirectory(Environment.SpecialFolder.ApplicationData);

    private static readonly string s_cacheDirectory = OperatingSystem.IsLinux()
        ? GetXdgAppDirectory("XDG_CACHE_HOME", ".cache")
        : Path.Combine(s_localDataDirectory, CacheFolderName);

    private static readonly string s_downloadCacheDirectory = Path.Combine(s_cacheDirectory, DownloadsFolderName);

    private static readonly string s_stateRootDirectory = OperatingSystem.IsLinux()
        ? GetXdgAppDirectory("XDG_STATE_HOME", Path.Combine(".local", "state"))
        : s_localDataDirectory;

    private static readonly string s_logsDirectory = Path.Combine(s_stateRootDirectory, LogsFolderName);



    internal static void CreateBootstrapLogger() => SerilogSetup.CreateBootstrapLogger(s_logsDirectory);

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<TopLevel>(ApplyGreyscaleTextOptions);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        serviceProvider.GetRequiredService<UnhandledExceptionHandler>().Register();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Exit += (_, _) => serviceProvider.Dispose();

            var startupVm = serviceProvider.GetRequiredService<StartupWindowViewModel>();
            var startupWindow = new StartupWindow { DataContext = startupVm };

            desktop.MainWindow = startupWindow;

            startupVm.InitializationCompleted += result =>
            {
                var mainWindowVm = serviceProvider.GetRequiredService<MainWindowViewModel>();
                mainWindowVm.GameListViewModel.LoadGames(result);

                var mainWindow = new MainWindow { DataContext = mainWindowVm };
                desktop.MainWindow = mainWindow;
                mainWindow.Show();
                startupWindow.Close();
            };

            RunStartup(startupVm, desktop, serviceProvider.GetRequiredService<ErrorDialogHost>());
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void ApplyGreyscaleTextOptions(TopLevel topLevel, TemplateAppliedEventArgs e)
    {
        TextOptions.SetTextRenderingMode(topLevel, TextRenderingMode.Antialias);
        TextOptions.SetTextHintingMode(topLevel, TextHintingMode.None);
    }

    private static async void RunStartup(StartupWindowViewModel vm, IClassicDesktopStyleApplicationLifetime desktop,
        ErrorDialogHost errorDialogHost)
    {
        try
        {
            await vm.InitializeAsync();
        }
        catch (Exception ex)
        {
            Log.ForContext<App>().Fatal(ex, "Fatal error occurred during startup");

            try
            {
                await errorDialogHost.ShowStartupFailureAsync(ex);
            }
            finally
            {
                desktop.Shutdown(1);
            }
        }
    }

    private static string GetAppDirectory(Environment.SpecialFolder baseFolder) => Path.Combine(
        Environment.GetFolderPath(baseFolder, Environment.SpecialFolderOption.DoNotVerify), AppFolderName);

    private static string GetBaseDirectory(Environment.SpecialFolder folder) =>
        Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);

    private static string GetXdgAppDirectory(string variableName, string defaultFolderInHome)
    {
        var value = Environment.GetEnvironmentVariable(variableName);
        var homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile,
            Environment.SpecialFolderOption.DoNotVerify);

        var baseDirectory = value is not null && Path.IsPathFullyQualified(value)
            ? value
            : Path.Combine(homeDirectory, defaultFolderInHome);

        return Path.Combine(baseDirectory, AppFolderName);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddApplicationServices(
            s_cacheDirectory,
            s_downloadCacheDirectory);
        services.AddInfrastructureServices(

            s_logsDirectory,
            s_cacheDirectory,
            s_settingsDirectory,
            s_localDataDirectory,
            s_userProfile,
            s_programData,
            s_roamingAppData,
            RestallDataBaseUrl);
        services.AddUIServices(s_logsDirectory);
    }
}
