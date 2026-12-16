// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Restall.Application.DTOs;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.DTOs.Requests;
using Restall.Application.DTOs.Responses;
using Restall.Application.Interfaces.Driven;
using Restall.Application.Interfaces.Driving;
using Restall.Application.UseCases.Requests;
using Restall.Domain.Entities;
using Restall.UI.Interfaces;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Restall.UI.ViewModels;

public sealed partial class ModViewModel : ViewModelBase
{
    private readonly IModManagementFacade _modManagementFacade;
    private readonly IOpenWebLinkUseCase _openWebLinkUseCase;
    private readonly IModSelectionDialogService _modSelectionDialogService;
    private readonly IFileExplorerService _fileExplorerService;
    private readonly IVersionCatalog _versionCatalog;

    private const string OutdatedTextColor = "#eb5a2f";
    private const string LatestUpdateTextColor = "#1ab652";

    private const int ActionMessageDurationMs = 5000;
    private const int CoverTargetWidth = 400;

    public ModViewModel(
        IModManagementFacade modManagementFacade,
        IOpenWebLinkUseCase openWebLinkUseCase,
        IModSelectionDialogService modSelectionDialogService,
        IVersionCatalog versionCatalog,
        IFileExplorerService fileExplorerService
    )
    {
        _modManagementFacade = modManagementFacade;
        _openWebLinkUseCase = openWebLinkUseCase;
        _modSelectionDialogService = modSelectionDialogService;
        _fileExplorerService = fileExplorerService;
        _versionCatalog = versionCatalog;
    }

    [ObservableProperty] public partial GameModViewModel? SelectedGame { get; set; }
    [ObservableProperty] public partial AsyncBitmap? SelectedGameCover { get; private set; }

    partial void OnSelectedGameChanged(GameModViewModel? value)
    {
        ReplaceSelectedGameCover(value);
        RefreshAvailableRenoDXBranches(value);
        NotifyAllCommandsChanged();
    }

    public void ApplyGameEntriesRefresh()
    {
        RefreshAvailableRenoDXBranches(SelectedGame);
        NotifyAllCommandsChanged();
    }

    public void ApplySelectedGame(GameModViewModel? value) => SelectedGame = value;

    private void ReplaceSelectedGameCover(GameModViewModel? selectedGame)
    {
        var previousCover = SelectedGameCover;

        SelectedGameCover = selectedGame is null
            ? null
            : new AsyncBitmap(selectedGame.CoverPath, CoverTargetWidth);

        previousCover?.Dispose();
    }

    private void NotifyAllCommandsChanged()
    {
        InstallReShadeCommand.NotifyCanExecuteChanged();
        UpdateReShadeCommand.NotifyCanExecuteChanged();
        UninstallReShadeCommand.NotifyCanExecuteChanged();
        UpdateRenoDXCommand.NotifyCanExecuteChanged();
        UninstallRenoDXCommand.NotifyCanExecuteChanged();
        RenoDXInstallButtonClickCommand.NotifyCanExecuteChanged();

        OnPropertyChanged(nameof(CanShowReShadeUpdate));
        OnPropertyChanged(nameof(ReShadeVersionTextColor));
        OnPropertyChanged(nameof(InstallReShadeButtonText));
        OnPropertyChanged(nameof(UpdateReShadeButtonText));
        OnPropertyChanged(nameof(UninstallReShadeButtonText));

        OnPropertyChanged(nameof(CanShowRenoDXUpdate));
        OnPropertyChanged(nameof(RenoDXVersionTextColor));
        OnPropertyChanged(nameof(RenoDXLatestVersionForBranch));
        OnPropertyChanged(nameof(IsRenoDXUpdateCheckUnavailable));
        OnPropertyChanged(nameof(RenoDXUpdateArrowText));
        OnPropertyChanged(nameof(SelectedRenoDXReleaseNotes));
        OnPropertyChanged(nameof(HasSelectedRenoDXReleaseNotes));
    }

    [RelayCommand]
    private async Task OpenWebLinkAsync(Uri? url)
    {
        if (url is null)
            return;

        var game = SelectedGame;
        var response = await Task.Run(() => _openWebLinkUseCase.Execute(url));

        if (game is not null && response is { IsSuccess: false, Message: { } message })
            ShowRenoDXInfoBoxMessage(game, message);
    }

    private static string GetDownloadProgressText(DownloadProgressReport report) =>
        report.PercentComplete >= 0
            ? $"""
               Downloading {report.Filename}
               {report.PercentComplete}%
               """
            : $"Downloading {report.Filename}";

    /* ---GAME CARD-------------------------------------------------------------------------------------------------------------- */
    [RelayCommand]
    private async Task OpenInExplorer(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            return;

        await Task.Run(() => _fileExplorerService.OpenFolderAsync(folder));
    }

    /* ---RESHADE-------------------------------------------------------------------------------------------------------------- */
    private async Task ExecuteReShadeActionAsync(Func<Progress<DownloadProgressReport>,
        Task<ModOperationResponse>> work)
    {
        var game = SelectedGame!;

        game.ReShadeMessageCts?.Cancel();
        var cts = new CancellationTokenSource();
        game.ReShadeMessageCts = cts;

        var progress = new Progress<DownloadProgressReport>(report =>
        {
            game.ReShadeModActionStatus = report.PercentComplete >= 0
                ? $"""
                   Downloading {report.Filename}
                   {report.PercentComplete}%
                   """
                : $"Downloading {report.Filename}";
            game.IsShowingReShadeActionMessage = true;
        });

        ModOperationResponse result;

        try
        {
            result = await Task.Run(() => work(progress));
        }
        catch (Exception)
        {
            ClearReShadeActionMessage(game);
            throw;
        }

        if (result.GameEntry is not null)
            game.GameEntry = result.GameEntry;

        game.NotifyGameStateChanged();
        RefreshAvailableRenoDXBranches(SelectedGame);
        NotifyAllCommandsChanged();
        game.ReShadeModActionStatus = result.Message;
        game.IsShowingReShadeActionMessage = true;

        DismissReShadeActionMessage(game, cts.Token);
    }

    private static void ClearReShadeActionMessage(GameModViewModel game)
    {
        game.ReShadeMessageCts?.Cancel();
        game.ReShadeModActionStatus = null;
        game.IsShowingReShadeActionMessage = false;
    }

    private static async void DismissReShadeActionMessage(GameModViewModel game, CancellationToken messageToken)
    {
        try
        {
            await Task.Delay(ActionMessageDurationMs, messageToken);
        }
        catch (OperationCanceledException)
        {
        }

        game.ReShadeModActionStatus = null;
        game.IsShowingReShadeActionMessage = false;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReShadeLatestVersionForBranch))]
    [NotifyPropertyChangedFor(nameof(ReShadeVersionTextColor))]
    [NotifyPropertyChangedFor(nameof(CanShowReShadeUpdate))]
    [NotifyCanExecuteChangedFor(nameof(UpdateReShadeCommand))]
    public partial ReShade.Branch SelectedReShadeBranch { get; set; } = ReShade.Branch.Stable;

    public string? ReShadeLatestVersionForBranch =>
        _versionCatalog.GetLatestReShadeVersion(SelectedReShadeBranch);

    public string? ReShadeVersionTextColor =>
        SelectedGame?.HasReShade == true
            ? CanShowReShadeUpdate ? OutdatedTextColor : LatestUpdateTextColor
            : null;

    public string InstallReShadeButtonText =>
        SelectedGame?.HasReShade == true ? "Reinstall" : "Install";

    public string UpdateReShadeButtonText => "Update";

    public string UninstallReShadeButtonText => "Uninstall";

    [RelayCommand(CanExecute = nameof(CanInstallReShade))]
    private async Task InstallReShadeAsync()
    {
        if (SelectedGame?.GameEntry is not { } gameEntry)
            return;

        var selection = await _modSelectionDialogService.ShowReShadeInstallDialogAsync(
            gameEntry.RecommendedArchitecture,
            gameEntry.RecommendedArchitectureHintText,
            gameEntry.ReShadeFilenameRecommendation);

        if (selection is null)
            return;

        var request = new InstallReShadeRequest(
            SelectedGame!.GetGame(),
            SelectedReShadeBranch,
            selection.Architecture,
            selection.Version,
            selection.Filename
        );

        await ExecuteReShadeActionAsync(p => _modManagementFacade.InstallOrUpdateReShadeAsync(request, p));
    }

    private bool CanInstallReShade => SelectedGame is not null;

    [RelayCommand(CanExecute = nameof(CanUpdateReShade))]
    private async Task UpdateReShadeAsync()
    {
        var installedFilename = SelectedGame?.ReShadeFilename;
        var latestVersion = ReShadeLatestVersionForBranch;

        if (installedFilename is null || latestVersion is null || SelectedGame?.GameEntry is not { } gameEntry)
            return;

        var request = new InstallReShadeRequest(
            SelectedGame!.GetGame(),
            SelectedReShadeBranch,
            gameEntry.RecommendedArchitecture,
            latestVersion,
            installedFilename
        );

        await ExecuteReShadeActionAsync(p => _modManagementFacade.InstallOrUpdateReShadeAsync(request, p));
    }

    private bool CanUpdateReShade => CanShowReShadeUpdate;

    [RelayCommand(CanExecute = nameof(CanUninstallReShade))]
    private Task UninstallReShadeAsync() =>
        ExecuteReShadeActionAsync(_ => _modManagementFacade.UninstallReShadeAsync(SelectedGame!.GetGame()));

    private bool CanUninstallReShade => SelectedGame?.HasReShade ?? false;

    public bool CanShowReShadeUpdate =>
        SelectedGame?.HasReShade == true &&
        SelectedGame.ReShadeBranchName == SelectedReShadeBranch &&
        SelectedGame.ReShadeUpdateCheck?.UpdateAvailable == true;

    /* ---RENODX-------------------------------------------------------------------------------------------------------------- */
    private async Task InstallRenoDXAsync()
    {
        var game = SelectedGame!;

        if (SelectedRenoDXBranch is not { } branch)
            return;

        var gameEntry = game.GameEntry;
        var renoDXEntry = gameEntry.RenoDXEntry;
        var architecture = gameEntry.RecommendedArchitecture;
        string? nightlyVersion = null;

        if (branch is RenoDX.Branch.Nightly || renoDXEntry.CanPickArchitecture)
        {
            ImmutableArray<RenoDXTagInfo> nightlies = branch is RenoDX.Branch.Nightly
                ? renoDXEntry.DownloadOptions?.Nightlies ?? []
                : [];
            var selection = await _modSelectionDialogService.ShowRenoDXInstallDialogAsync(nightlies,
                renoDXEntry.CanPickArchitecture, gameEntry.RecommendedArchitecture,
                renoDXEntry.ArchitecturePickHintText, gameEntry.RecommendedArchitectureHintText);

            if (selection is null)
                return;

            architecture = selection.Architecture;
            nightlyVersion = selection.NightlyVersion;
        }

        await RunRenoDXInstallAsync(game,
            new RenoDXInstallRequest(game.GetGame(), branch, architecture, nightlyVersion));
    }

    private async Task RunRenoDXInstallAsync(GameModViewModel game, RenoDXInstallRequest request)
    {
        var progress = CreateRenoDXDownloadProgress(game);

        try
        {
            var response = await Task.Run(() => _modManagementFacade.InstallOrUpdateRenoDXAsync(request, progress));

            ShowRenoDXResponse(game, response.Message, response.GameEntry);
        }
        catch (Exception)
        {
            ClearRenoDXInfoBoxMessage(game);
            throw;
        }
    }

    private static Progress<DownloadProgressReport> CreateRenoDXDownloadProgress(GameModViewModel game) =>
        new(report => ShowRenoDXInstallProgress(game, GetDownloadProgressText(report)));

    private void ShowRenoDXResponse(GameModViewModel game, string message, GameEntry? gameEntry)
    {
        if (gameEntry is not null)
            game.GameEntry = gameEntry;

        game.NotifyGameStateChanged();
        RefreshAvailableRenoDXBranches(SelectedGame);
        NotifyAllCommandsChanged();
        ShowRenoDXInfoBoxMessage(game, message);
    }

    private static void ShowRenoDXInstallProgress(GameModViewModel game, string progressText)
    {
        game.RenoDXMessageCts?.Cancel();
        game.RenoDXMessage = progressText;
    }

    private static void ShowRenoDXInfoBoxMessage(GameModViewModel game, string message)
    {
        game.RenoDXMessageCts?.Cancel();
        var dismissal = new CancellationTokenSource();

        game.RenoDXMessageCts = dismissal;
        game.RenoDXMessage = message;

        DismissRenoDXInfoBoxMessage(game, dismissal.Token);
    }

    private static void ClearRenoDXInfoBoxMessage(GameModViewModel game)
    {
        game.RenoDXMessageCts?.Cancel();
        game.RenoDXMessage = null;
    }

    private static async void DismissRenoDXInfoBoxMessage(GameModViewModel game, CancellationToken messageToken)
    {
        try
        {
            await Task.Delay(ActionMessageDurationMs, messageToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        game.RenoDXMessage = null;
    }

    private bool _isAdjustingRenoDXBranchSelection;

    private UpdateAvailability? SelectedRenoDXBranchVersion =>
        SelectedRenoDXBranch is { } branch
            ? SelectedGame?.RenoDXEntry.BranchVersions.GetValueOrDefault(branch)
            : null;

    public ImmutableArray<RenoDXReleaseNotes> SelectedRenoDXReleaseNotes =>
        SelectedRenoDXBranch is { } branch && SelectedGame is { } game
            ? game.RenoDXEntry.BranchReleaseNotes.GetValueOrDefault(branch, [])
            : [];

    public bool HasSelectedRenoDXReleaseNotes => !SelectedRenoDXReleaseNotes.IsEmpty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RenoDXLatestVersionForBranch))]
    [NotifyPropertyChangedFor(nameof(RenoDXVersionTextColor))]
    [NotifyPropertyChangedFor(nameof(CanShowRenoDXUpdate))]
    [NotifyPropertyChangedFor(nameof(IsRenoDXUpdateCheckUnavailable))]
    [NotifyPropertyChangedFor(nameof(RenoDXUpdateArrowText))]
    [NotifyPropertyChangedFor(nameof(SelectedRenoDXReleaseNotes))]
    [NotifyPropertyChangedFor(nameof(HasSelectedRenoDXReleaseNotes))]
    [NotifyCanExecuteChangedFor(nameof(UpdateRenoDXCommand))]
    public partial RenoDX.Branch? SelectedRenoDXBranch { get; set; }

    partial void OnSelectedRenoDXBranchChanged(RenoDX.Branch? value)
    {
        if (!_isAdjustingRenoDXBranchSelection && value is not null && SelectedGame is { } game)
            game.LastSelectedRenoDXBranch = value;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShowRenoDXBranchSelector))]
    public partial IReadOnlyList<RenoDX.Branch> AvailableRenoDXBranches { get; set; } = [];

    public string? RenoDXLatestVersionForBranch => SelectedRenoDXBranchVersion?.LatestVersion;

    public string? RenoDXUpdateArrowText => CanShowRenoDXUpdate ? $"-> {RenoDXLatestVersionForBranch}" : null;

    public bool IsRenoDXUpdateCheckUnavailable =>
        SelectedGame?.HasRenoDX == true && SelectedRenoDXBranchVersion is { IsUpdateCheckAvailable: false };

    public string RenoDXUpdateCheckUnavailableText => "Update checks are not available for this branch.";

    public bool CanShowRenoDXBranchSelector => AvailableRenoDXBranches.Count > 1;

    private void RefreshAvailableRenoDXBranches(GameModViewModel? game)
    {
        _isAdjustingRenoDXBranchSelection = true;

        AvailableRenoDXBranches = game?.RenoDXEntry.DownloadOptions?.Branches ?? [];
        SelectedRenoDXBranch = GetRenoDXBranchToSelect(game, AvailableRenoDXBranches);

        OnPropertyChanged(nameof(SelectedRenoDXBranch));

        _isAdjustingRenoDXBranchSelection = false;
    }

    private static RenoDX.Branch? GetRenoDXBranchToSelect(GameModViewModel? game,
        IReadOnlyList<RenoDX.Branch> branches) => game switch
        {
            { LastSelectedRenoDXBranch: { } lastSelected } when branches.Contains(lastSelected) => lastSelected,
            { RenoDXBranchName: { } installedBranch } when branches.Contains(installedBranch) => installedBranch,
            _ when branches.Count > 0 => branches[0],
            _ => null
        };

    public string? RenoDXVersionTextColor =>
        SelectedGame?.HasRenoDX == true
            ? CanShowRenoDXUpdate ? OutdatedTextColor : LatestUpdateTextColor
            : null;

    [RelayCommand(CanExecute = nameof(CanClickRenoDXInstallButton))]
    private async Task RenoDXInstallButtonClickAsync()
    {
        if (SelectedGame?.RenoDXEntry is { ManualSource: { } manualSource })
        {
            await OpenWebLinkAsync(manualSource.Url);

            return;
        }

        await InstallRenoDXAsync();
    }

    private bool CanClickRenoDXInstallButton => SelectedGame?.CanUseRenoDXInstallButton == true;

    private bool CanUpdateRenoDX => CanShowRenoDXUpdate;

    [RelayCommand(CanExecute = nameof(CanUpdateRenoDX))]
    private async Task UpdateRenoDXAsync()
    {
        var game = SelectedGame!;

        if (SelectedRenoDXBranch is not { } branch)
            return;

        await RunRenoDXInstallAsync(game,
            new RenoDXInstallRequest(game.GetGame(), branch, game.GameEntry.RecommendedArchitecture));
    }

    private bool CanUninstallRenoDX => SelectedGame?.HasRenoDX ?? false;

    [RelayCommand(CanExecute = nameof(CanUninstallRenoDX))]
    private async Task UninstallRenoDXAsync()
    {
        var game = SelectedGame!;
        var gameModel = game.GetGame();
        var response = await Task.Run(() => _modManagementFacade.UninstallRenoDXAsync(gameModel));

        ShowRenoDXResponse(game, response.Message, response.GameEntry);
    }

    public bool CanShowRenoDXUpdate =>
        SelectedGame?.HasRenoDX == true && SelectedRenoDXBranchVersion?.UpdateAvailable == true;
}
