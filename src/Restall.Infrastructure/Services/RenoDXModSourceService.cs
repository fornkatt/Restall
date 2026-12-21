// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Common;
using Restall.Application.DTOs.RenoDXDTOs;
using Restall.Application.Interfaces.Driven;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using static Restall.Application.Common.TestResult;
using static Restall.Application.Interfaces.Driven.FetchRenoDXModsFailure;

namespace Restall.Infrastructure.Services;

internal sealed partial class RenoDXModSourceService : IRenoDXModSourceService
{
    internal const string HttpClientName = nameof(RenoDXModSourceService);
    private const string DatabaseUrl = "https://raw.githubusercontent.com/RankFTW/rhi-repo/main/database/";
    private const string GameModsUrl = DatabaseUrl + "RenoDXdb.json";
    private const string UnrealGenericModsUrl = DatabaseUrl + "RenoDXdb-unreal.json";
    private const string UnityGenericModsUrl = DatabaseUrl + "RenoDXdb-unity.json";

    private static readonly JsonSerializerOptions s_jsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    private readonly ILogger<RenoDXModSourceService> _logger;
    private readonly IHttpClientFactory _clientFactory;

    public RenoDXModSourceService(
        ILogger<RenoDXModSourceService> logger,
        IHttpClientFactory clientFactory)
    {
        _logger = logger;
        _clientFactory = clientFactory;
    }

    public Task<TestPartialResult<ImmutableArray<RenoDXGameMod>, FetchRenoDXModsFailure>>
        FetchGameModsAsync(CancellationToken cancellationToken = default) =>
        FetchEntriesAsync<RenoDXGameMod>(GameModsUrl, cancellationToken);

    public Task<TestPartialResult<ImmutableArray<RenoDXUnrealGenericMod>, FetchRenoDXModsFailure>>
        FetchUnrealGenericModsAsync(CancellationToken cancellationToken = default) =>
        FetchEntriesAsync<RenoDXUnrealGenericMod>(UnrealGenericModsUrl, cancellationToken);

    public Task<TestPartialResult<ImmutableArray<RenoDXUnityGenericMod>, FetchRenoDXModsFailure>>
        FetchUnityGenericModsAsync(CancellationToken cancellationToken = default) =>
        FetchEntriesAsync<RenoDXUnityGenericMod>(UnityGenericModsUrl, cancellationToken);

    private async Task<TestPartialResult<ImmutableArray<T>, FetchRenoDXModsFailure>> FetchEntriesAsync<T>(string url,
        CancellationToken cancellationToken = default) where T : class
    {
        LogRenoDXDatabaseFileFetchStart(url);

        JsonElement[]? elements;

        try
        {
            var httpClient = _clientFactory.CreateClient(HttpClientName);
            var json = await httpClient.GetByteArrayAsync(url, cancellationToken);
            elements = JsonSerializer.Deserialize<JsonElement[]>(json);
        }
        catch (HttpRequestException ex)
        {
            LogRenoDXDatabaseFileDownloadFailure(url, ex);

            return Failure(new Unavailable());
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            LogRenoDXDatabaseFileRequestTimeout(url, ex);

            return Failure(new Unavailable());
        }
        catch (JsonException ex)
        {
            LogRenoDXDatabaseFileParseFailure(url, ex);

            return Failure(new Unavailable());
        }

        if (elements is null)
        {
            LogRenoDXDatabaseFileArrayNotFound(url);

            return Failure(new Unavailable());
        }

        var entries = ImmutableArray.CreateBuilder<T>(elements.Length);

        foreach (var element in elements)
        {
            var entry = ReadEntry<T>(url, element);

            if (entry is not null)
                entries.Add(entry);
        }

        var skippedCount = elements.Length - entries.Count;

        LogRenoDXDatabaseFileReadComplete(entries.Count, url, skippedCount);

        if (skippedCount > 0)
            return Partial(entries.DrainToImmutable());

        return Ok(entries.DrainToImmutable());
    }

    private T? ReadEntry<T>(string url, JsonElement element) where T : class
    {
        T? entry;

        try
        {
            entry = element.Deserialize<T>(s_jsonOptions);
        }
        catch (JsonException ex)
        {
            LogRenoDXDatabaseFileEntryReadFailure(url, element.GetRawText(), ex);
            return null;
        }

        if (entry is null)
            LogRenoDXDatabaseFileEntryNotFound(url);

        return entry;
    }
}
