// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs;
using Restall.Infrastructure.Services;
using Restall.Infrastructure.Tests.Fakes;
using System.Net;
using System.Text;

namespace Restall.Infrastructure.Tests.ServiceTests;

public class GameManifestSourceServiceTests
{
    private const string BaseUrl = "https://restalltests.com/";
    private const string NonGameUrl = BaseUrl + "manifests/non-game.json";
    private const string NonGameExecutablesUrl = BaseUrl + "manifests/non-game-executables.json";

    [Fact]
    public async Task FetchNonGameRulesAsync_ValidFile_ReturnsSuccessWithRules()
    {
        // Arrange
        string[] expectedKeywords = ["Test Tool"];
        string[] expectedSuffixes = ["Test Suffix"];
        var handler = new FakeHttpMessageHandler();
        handler.RespondWith(NonGameUrl, JsonResponse("""
                                                     {
                                                         "keywords": ["Test Tool"],
                                                         "suffixes": ["Test Suffix"]
                                                     }
                                                     """));
        var sut = CreateService(handler);

        // Act
        var result = await sut.FetchNonGameRulesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(expectedKeywords, result.Value!.Keywords);
        Assert.Equal(expectedSuffixes, result.Value.Suffixes);
    }
    [Fact]
    public async Task FetchNonGameRulesAsync_MissingField_ReturnsJsonParseFailure()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        handler.RespondWith(NonGameUrl, JsonResponse("""{ "keywords": ["Test Tool"] }"""));
        var sut = CreateService(handler);

        // Act
        var result = await sut.FetchNonGameRulesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.JsonParseFailure, result.ErrorType);
    }
    [Fact]
    public async Task FetchNonGameRulesAsync_InvalidJson_ReturnsJsonParseFailure()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        handler.RespondWith(NonGameUrl, JsonResponse("""{ "keywords": ["""));
        var sut = CreateService(handler);

        // Act
        var result = await sut.FetchNonGameRulesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.JsonParseFailure, result.ErrorType);
    }
    [Fact]
    public async Task FetchNonGameRulesAsync_NullContent_ReturnsJsonParseFailure()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        handler.RespondWith(NonGameUrl, JsonResponse("null"));
        var sut = CreateService(handler);

        // Act
        var result = await sut.FetchNonGameRulesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.JsonParseFailure, result.ErrorType);
    }
    [Fact]
    public async Task FetchNonGameRulesAsync_FileUnreachable_ReturnsDownloadFailed()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        handler.RespondWith(NonGameUrl, new HttpResponseMessage(HttpStatusCode.NotFound));
        var sut = CreateService(handler);

        // Act
        var result = await sut.FetchNonGameRulesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.DownloadFailed, result.ErrorType);
        Assert.IsType<HttpRequestException>(result.Exception);
    }

    [Fact]
    public async Task FetchNonGameExecutableRulesAsync_ValidFile_ReturnsSuccessWithRules()
    {
        // Arrange
        string[] expectedKeywords = ["TestLauncher"];
        var handler = new FakeHttpMessageHandler();
        handler.RespondWith(NonGameExecutablesUrl, JsonResponse("""{ "keywords": ["TestLauncher"] }"""));
        var sut = CreateService(handler);

        // Act
        var result = await sut.FetchNonGameExecutableRulesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(expectedKeywords, result.Value!.Keywords);
    }

    private static GameManifestSourceService CreateService(FakeHttpMessageHandler handler) =>
        new(new FakeHttpClientFactory(handler), new RestallDataUrls(BaseUrl));
    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
