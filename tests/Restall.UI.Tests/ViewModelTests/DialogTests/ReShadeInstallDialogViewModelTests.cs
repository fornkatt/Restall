// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.ReShadeDTOs;
using Restall.Domain.Common.Enums;
using Restall.UI.Tests.Fakes;
using Restall.UI.ViewModels.Dialogs;

namespace Restall.UI.Tests.ViewModelTests.DialogTests;

public sealed class ReShadeInstallDialogViewModelTests
{
    private static readonly ReShadeFilenameOption s_apiOption = new("Test API", "test.dll", "test.dll", null);

    private static readonly ReShadeFilenameOption s_externalLoaderOption =
        new("Test loader", "ReShade64.dll", "ReShade32.dll", null);

    private static readonly ReShadeFilenameRecommendation s_filenameRecommendation =
        new(s_apiOption, "Test filename hint", null, [s_apiOption], [s_externalLoaderOption]);

    [Fact]
    public void BuildResult_RecommendedArchitectureIsX32_ReturnsSelectionWithX32()
    {
        var sut = new ReShadeInstallDialogViewModel(new FakeOpenWebLinkUseCase(), ["6.5.0"], Architecture.X32,
            "Test hint", s_filenameRecommendation);

        var actual = sut.BuildResult();

        Assert.Equal(Architecture.X32, actual?.Architecture);
    }

    [Fact]
    public void BuildResult_UserSelects64BitAfterX32Recommendation_ReturnsSelectionWithX64()
    {
        var sut = new ReShadeInstallDialogViewModel(new FakeOpenWebLinkUseCase(), ["6.5.0"], Architecture.X32,
            "Test hint", s_filenameRecommendation)
        { Is64BitSelected = true };

        var actual = sut.BuildResult();

        Assert.Equal(Architecture.X64, actual?.Architecture);
    }


    [Fact]
    public void BuildResult_UserSelects32BitWithExternalLoaderRow_ReturnsReShade32DllWithX32()
    {
        var sut = new ReShadeInstallDialogViewModel(new FakeOpenWebLinkUseCase(), ["6.5.0"], Architecture.X64,
            "Test hint", s_filenameRecommendation);
        sut.SelectedAdvancedOption = sut.AdvancedOptions.Single(option => option.Filename64Bit == "ReShade64.dll");
        sut.Is32BitSelected = true;

        var actual = sut.BuildResult();

        Assert.Equal("ReShade32.dll", actual?.Filename);
        Assert.Equal(Architecture.X32, actual?.Architecture);
    }
}
