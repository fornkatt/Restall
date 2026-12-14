// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Infrastructure.DTOs;

namespace Restall.Infrastructure.Tests.DTOTests;

public class HostFoldersTests
{
    [Fact]
    public void FromEnvironment_ConfigHome_IsConfigFolderUnderUserProfile()
    {
        // Act
        var actual = HostFolders.FromEnvironment();
        var expected = Path.Combine(actual.UserProfile, ".config");
        // Assert
        Assert.Equal(expected, actual.ConfigHome);
    }

    [Fact]
    public void FromEnvironment_DataHome_IsLocalShareFolderUnderUserProfile()
    {
        // Act
        var actual = HostFolders.FromEnvironment();
        var expected = Path.Combine(actual.UserProfile, ".local", "share");
        // Assert
        Assert.Equal(expected, actual.DataHome);
    }

}
