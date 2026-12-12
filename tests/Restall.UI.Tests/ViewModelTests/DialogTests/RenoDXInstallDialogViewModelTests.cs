// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Domain.Common.Enums;
using Restall.UI.ViewModels.Dialogs;

namespace Restall.UI.Tests.ViewModelTests.DialogTests;

public sealed class RenoDXInstallDialogViewModelTests
{
    [Fact]
    public void BuildResult_UserSelects32BitAfterX64Recommendation_ReturnsSelectionWithX32()
    {
        var sut = new RenoDXInstallDialogViewModel([], true, Architecture.X64, "Test pick hint", "Test hint")
        {
            Is32BitSelected = true
        };

        var actual = sut.BuildResult();

        Assert.Equal(Architecture.X32, actual?.Architecture);
    }
}
