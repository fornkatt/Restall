// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;
using Restall.Infrastructure.Helpers;

namespace Restall.Infrastructure.Tests.HelperTests;

public class GetPathAvailabilityTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("restall-tests").FullName;
    public void Dispose() => Directory.Delete(_root, recursive: true);


    [Fact]
    public void GetPathAvailability_ExistingFolder_ReturnsFound()
    {
        // Act
        var actual = GameScanHelper.GetPathAvailability(_root);
        // Assert
        Assert.Equal(SourcePresence.Found, actual.Presence);
    }
    [Fact]
    public void GetPathAvailability_MissingFolder_ReturnsNotFound()
    {
        // Act
        var actual = GameScanHelper.GetPathAvailability(Path.Combine(_root, "missing"));
        // Assert
        Assert.Equal(SourcePresence.NotFound, actual.Presence);
    }


}
