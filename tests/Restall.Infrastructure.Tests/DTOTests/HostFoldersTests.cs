// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs;

namespace Restall.Infrastructure.Tests.DTOTests;

public class HostFoldersTests
{
    [Fact]
    public void ConfigHome_IsConfigFolderUnderUserProfile()
    {
        // Arrange
        var sut = new HostFolders("home", "programData", "roaming");

        // Act
        var actual = sut.ConfigHome;

        // Assert
        Assert.Equal(Path.Combine("home", ".config"), actual);
    }

    [Fact]
    public void DataHome_IsLocalShareFolderUnderUserProfile()
    {
        // Arrange
        var sut = new HostFolders("home", "programData", "roaming");

        // Act
        var actual = sut.DataHome;

        // Assert
        Assert.Equal(Path.Combine("home", ".local", "share"), actual);
    }


}
