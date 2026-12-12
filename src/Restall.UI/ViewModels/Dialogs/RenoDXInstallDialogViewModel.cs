// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Domain.Common.Enums;
using Restall.UI.DTOs;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Restall.UI.ViewModels.Dialogs;

public sealed partial class RenoDXInstallDialogViewModel : ObservableObject
{
    public RenoDXInstallDialogViewModel(
        IReadOnlyList<RenoDXTagInfo> availableVersions,
        bool canPickArchitecture,
        Architecture recommendedArchitecture,
        string architecturePickHintText,
        string recommendedArchitectureHintText
    )
    {
        AvailableVersions = availableVersions;
        CanPickArchitecture = canPickArchitecture;
        Is32BitSelected = recommendedArchitecture == Architecture.X32;
        ArchitecturePickHintText = architecturePickHintText;
        RecommendedArchitectureHintText = recommendedArchitectureHintText;
        _selectedVersion = availableVersions.FirstOrDefault();
    }

    public event EventHandler? CloseRequested;

    public IReadOnlyList<RenoDXTagInfo> AvailableVersions { get; }

    public bool HasAvailableVersions => AvailableVersions.Count > 0;
    public bool CanPickArchitecture { get; }
    public string ArchitecturePickHintText { get; }
    public string RecommendedArchitectureHintText { get; }


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CommitNotes))]
    [NotifyPropertyChangedFor(nameof(HasCommitNotes))]
    [NotifyPropertyChangedFor(nameof(CanConfirm))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private RenoDXTagInfo? _selectedVersion;

    public ImmutableArray<string> CommitNotes => SelectedVersion?.CommitNotes ?? [];
    public bool HasCommitNotes => CommitNotes.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Is64BitSelected))]
    public partial bool Is32BitSelected { get; set; }

    public bool Is64BitSelected
    {
        get => !Is32BitSelected;
        set => Is32BitSelected = !value;
    }

    public bool CanConfirm => !HasAvailableVersions || SelectedVersion is not null;
    public bool WasConfirmed { get; private set; }

    public RenoDXInstallSelection? BuildResult() =>
        CanConfirm
            ? new RenoDXInstallSelection(SelectedVersion?.Version,
                Is32BitSelected ? Architecture.X32 : Architecture.X64)
            : null;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        WasConfirmed = true;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(this, EventArgs.Empty);
}
