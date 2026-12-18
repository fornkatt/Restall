// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia.Controls.ApplicationLifetimes;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Interfaces.Driving;
using Restall.Domain.Common.Enums;
using Restall.Domain.Entities;
using Restall.UI.DTOs;
using Restall.UI.Interfaces;
using Restall.UI.ViewModels.Dialogs;
using Restall.UI.Views.Dialogs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Restall.UI.Services;

public sealed class ModSelectionDialogService : IModSelectionDialogService
{
    private readonly IVersionCatalog _versionCatalog;
    private readonly IOpenWebLinkUseCase _openWebLinkUseCase;

    public ModSelectionDialogService(
        IVersionCatalog versionCatalog,
        IOpenWebLinkUseCase openWebLinkUseCase
    )
    {
        _versionCatalog = versionCatalog;
        _openWebLinkUseCase = openWebLinkUseCase;
    }

    public async Task<ReShadeInstallSelectionDto?> ShowReShadeInstallDialogAsync(Architecture recommendedArchitecture,
        string recommendedArchitectureHintText, ReShadeFilenameRecommendation filenameRecommendation)
    {
        var mainWindow = (Avalonia.Application.Current?.ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

        if (mainWindow is null) return null;

        var versions = _versionCatalog.GetAvailableReShadeVersions(ReShade.Branch.Stable);

        if (versions.Length == 0)
        {
            return null;
        }

        var vm = new ReShadeInstallDialogViewModel(_openWebLinkUseCase, versions, recommendedArchitecture,
            recommendedArchitectureHintText, filenameRecommendation);
        var dialog = new ReShadeInstallDialog { DataContext = vm };

        await dialog.ShowDialog(mainWindow);

        return vm.WasConfirmed ? vm.BuildResult() : null;
    }

    public async Task<RenoDXInstallSelection?> ShowRenoDXInstallDialogAsync(
        IReadOnlyList<RenoDXTagInfo> nightlies,
        bool canPickArchitecture, Architecture recommendedArchitecture,
        string architecturePickHintText,
        string recommendedArchitectureHintText)
    {
        var mainWindow = (Avalonia.Application.Current?.ApplicationLifetime
            as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

        if (mainWindow is null)
            return null;

        if (nightlies.Count == 0 && !canPickArchitecture)
            return null;

        var vm = new RenoDXInstallDialogViewModel(nightlies, canPickArchitecture, recommendedArchitecture,
            architecturePickHintText, recommendedArchitectureHintText);
        var dialog = new RenoDXInstallDialog { DataContext = vm };

        await dialog.ShowDialog(mainWindow);

        return vm.WasConfirmed ? vm.BuildResult() : null;
    }
}
