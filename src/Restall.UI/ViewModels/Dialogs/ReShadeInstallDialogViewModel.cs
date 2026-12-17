// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Application.Interfaces.Driving;
using Restall.Domain.Common.Enums;
using Restall.UI.DTOs;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;

namespace Restall.UI.ViewModels.Dialogs;

public sealed partial class ReShadeInstallDialogViewModel : ObservableObject
{
    private readonly IOpenWebLinkUseCase _openWebLinkUseCase;
    private readonly Uri? _lookupLinkUrl;

    public ReShadeInstallDialogViewModel(
        IOpenWebLinkUseCase openWebLinkUseCase,
        IReadOnlyList<string> availableVersions,
        Architecture recommendedArchitecture,
        string recommendedArchitectureHintText,
        ReShadeFilenameRecommendation filenameRecommendation
    )
    {
        _openWebLinkUseCase = openWebLinkUseCase;
        _lookupLinkUrl = filenameRecommendation.LookupLink?.Url;

        AvailableVersions = availableVersions;
        RecommendedArchitectureHintText = recommendedArchitectureHintText;
        RecommendedFilenameHintText = filenameRecommendation.HintText;
        LookupLinkLabel = filenameRecommendation.LookupLink?.Label;
        ApiOptions = GetApiOptionsWith(filenameRecommendation.Option);
        SelectedVersion = availableVersions.FirstOrDefault();

        if (AdvancedOptions.Contains(filenameRecommendation.Option))
            SelectedAdvancedOption = filenameRecommendation.Option;
        else
            SelectedApiOption = filenameRecommendation.Option;

        Is32BitSelected = recommendedArchitecture == Architecture.X32;
        IsVersionExpanded = true;
    }

    public event EventHandler? CloseRequested;

    public IReadOnlyList<string> AvailableVersions { get; }

    public string RecommendedArchitectureHintText { get; }

    public string RecommendedFilenameHintText { get; }

    public string? LookupLinkLabel { get; }

    public string? LookupLinkAddress => _lookupLinkUrl?.AbsoluteUri;

    public bool HasLookupLink => _lookupLinkUrl is not null;

    [ObservableProperty] public partial string? LookupLinkStatus { get; private set; }

    public IReadOnlyList<ReShadeFilenameOption> ApiOptions { get; }

    public IReadOnlyList<ReShadeFilenameOption> AdvancedOptions { get; } = ReShadeFilenameOption.AdvancedOptions;

    [ObservableProperty] public partial bool IsVersionExpanded { get; set; }

    [ObservableProperty] public partial bool IsFilenameExpanded { get; set; }

    [ObservableProperty] public partial bool IsAdvancedExpanded { get; set; }

    partial void OnIsVersionExpandedChanged(bool value)
    {
        if (value)
            IsFilenameExpanded = false;
    }

    partial void OnIsFilenameExpandedChanged(bool value)
    {
        if (!value)
            return;

        IsVersionExpanded = false;
        IsAdvancedExpanded = SelectedAdvancedOption is not null;
    }

    partial void OnSelectedVersionChanged(string? value)
    {
        if (value is null)
            return;

        IsVersionExpanded = false;
        IsFilenameExpanded = true;
    }

    partial void OnSelectedApiOptionChanged(ReShadeFilenameOption? value)
    {
        if (value is null)
            return;

        SelectedAdvancedOption = null;
        IsFilenameExpanded = false;
    }

    partial void OnSelectedAdvancedOptionChanged(ReShadeFilenameOption? value)
    {
        if (value is null)
            return;

        SelectedApiOption = null;
        IsFilenameExpanded = false;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConfirm))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial string? SelectedVersion { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedFilename))]
    [NotifyPropertyChangedFor(nameof(SelectedFilenameLabel))]
    [NotifyPropertyChangedFor(nameof(SelectedFilenameNotice))]
    [NotifyPropertyChangedFor(nameof(CanConfirm))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial ReShadeFilenameOption? SelectedApiOption { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedFilename))]
    [NotifyPropertyChangedFor(nameof(SelectedFilenameLabel))]
    [NotifyPropertyChangedFor(nameof(SelectedFilenameNotice))]
    [NotifyPropertyChangedFor(nameof(CanConfirm))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial ReShadeFilenameOption? SelectedAdvancedOption { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Is64BitSelected))]
    [NotifyPropertyChangedFor(nameof(SelectedFilename))]
    public partial bool Is32BitSelected { get; set; }

    public bool Is64BitSelected
    {
        get => !Is32BitSelected;
        set => Is32BitSelected = !value;
    }

    public string? SelectedFilename => SelectedFilenameOption?.GetFilename(SelectedArchitecture);

    public string? SelectedFilenameLabel => SelectedFilenameOption?.Label;

    public string? SelectedFilenameNotice => SelectedFilenameOption?.Notice;

    public bool WasConfirmed { get; private set; }

    public bool CanConfirm => SelectedVersion is not null
                              && SelectedFilenameOption is not null;

    private ReShadeFilenameOption? SelectedFilenameOption => SelectedApiOption ?? SelectedAdvancedOption;

    private Architecture SelectedArchitecture => Is32BitSelected
        ? Architecture.X32
        : Architecture.X64;

    private static ImmutableArray<ReShadeFilenameOption> GetApiOptionsWith(ReShadeFilenameOption recommendedOption)
    {
        var isListed = ReShadeFilenameOption.ApiOptions.Contains(recommendedOption)
                       || ReShadeFilenameOption.AdvancedOptions.Contains(recommendedOption);

        if (isListed)
            return ReShadeFilenameOption.ApiOptions;

        return [recommendedOption, .. ReShadeFilenameOption.ApiOptions];
    }

    public ReShadeInstallSelectionDto? BuildResult() =>
        CanConfirm
            ? new ReShadeInstallSelectionDto(
                SelectedVersion!,
                SelectedFilename!,
                SelectedArchitecture
            )
            : null;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        WasConfirmed = true;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private async Task OpenLookupLinkAsync()
    {
        if (_lookupLinkUrl is null)
            return;

        var response = await Task.Run(() => _openWebLinkUseCase.Execute(_lookupLinkUrl));

        LookupLinkStatus = response.IsSuccess ? null : response.Message;
    }
}
