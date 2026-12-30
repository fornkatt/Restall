// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Application.DTOs.ManifestDTOs;

namespace Restall.Application.Interfaces.Driven;
/// <summary>
/// Fetches the rules for names that aren't games from the Restall-Data manifest.
/// <br/>
/// <para>
/// Possible ResultErrors:
/// <br/>
/// <see cref="ErrorType.DownloadFailed"/>
/// <br/>
/// <see cref="ErrorType.NetworkTimeout"/>
/// <br/>
/// <see cref="ErrorType.JsonParseFailure"/>
/// </para>
/// </summary>
public interface IGameManifestSourceService
{
    Task<Result<NonGameRules>> FetchNonGameRulesAsync(CancellationToken cancellationToken = default);
    Task<Result<NonGameExecutableRules>> FetchNonGameExecutableRulesAsync(CancellationToken cancellationToken = default);
    Task<Result<PreferredExeFolderRules>> FetchPreferredExeFolderRulesAsync(CancellationToken cancellationToken = default);



}
