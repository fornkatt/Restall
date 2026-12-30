// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.ManifestDTOs;
using Restall.Application.Interfaces.Driven;
using Restall.Infrastructure.DTOs;
using System.Text.Json;

namespace Restall.Infrastructure.Services;

internal sealed class GameManifestSourceService : IGameManifestSourceService
{
    internal const string HttpClientName = nameof(GameManifestSourceService);

    private const string NonGameFileName = "non-game.json";
    private const string NonGameExecutableFileName = "non-game-executables.json";
    private const string PreferredExeFoldersFileName = "preferred-exe-folders.json";

    private static readonly JsonSerializerOptions s_jsonSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    private readonly IHttpClientFactory _clientFactory;
    private readonly RestallDataUrls _restallDataUrls;

    public GameManifestSourceService(
        IHttpClientFactory clientFactory,
        RestallDataUrls restallDataUrls
    )
    {
        _clientFactory = clientFactory;
        _restallDataUrls = restallDataUrls;
    }

    public Task<Result<NonGameRules>> FetchNonGameRulesAsync(CancellationToken cancellationToken = default) =>
        FetchManifestAsync<NonGameRules>(_restallDataUrls.Manifests + NonGameFileName, cancellationToken);

    public Task<Result<NonGameExecutableRules>> FetchNonGameExecutableRulesAsync(CancellationToken cancellationToken = default) =>
        FetchManifestAsync<NonGameExecutableRules>(_restallDataUrls.Manifests + NonGameExecutableFileName,
            cancellationToken);

    public async Task<Result<PreferredExeFolderRules>> FetchPreferredExeFolderRulesAsync(
        CancellationToken cancellationToken = default)
    {
        var rulesResult = await FetchManifestAsync<PreferredExeFolderRules>(
            _restallDataUrls.Manifests + PreferredExeFoldersFileName, cancellationToken);
        if (!rulesResult.IsSuccess)
            return rulesResult;

        return Result<PreferredExeFolderRules>.Success(rulesResult.Value! with
        {
            Subfolders = [.. rulesResult.Value.Subfolders.Select(s => s.Replace('/', Path.DirectorySeparatorChar))]
        });
    }

    private async Task<Result<T>> FetchManifestAsync<T>(string url, CancellationToken cancellationToken)
        where T : class
    {
        T? manifest;
        try
        {
            var httpClient = _clientFactory.CreateClient(HttpClientName);
            var json = await httpClient.GetByteArrayAsync(url, cancellationToken);
            manifest = JsonSerializer.Deserialize<T>(json, s_jsonSerializerOptions);
        }
        catch (HttpRequestException ex)
        {
            return Result<T>.Error($"Could not download manifest file \"{url}\"", ErrorType.DownloadFailed, ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return Result<T>.Error($"Request to \"{url}\" timed out", ErrorType.NetworkTimeout, ex);
        }
        catch (JsonException ex)
        {
            return Result<T>.Error($"Could not parse manifest file \"{url}\"", ErrorType.JsonParseFailure, ex);
        }

        if (manifest is null)
            return Result<T>.Error($"Manifest file \"{url}\" contains 'null'", ErrorType.JsonParseFailure);

        return Result<T>.Success(manifest);
    }
}
