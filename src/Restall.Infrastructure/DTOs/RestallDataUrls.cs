// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Infrastructure.DTOs;

internal sealed record RestallDataUrls(string BaseUrl)
{
    private const string ManifestsFolderName = "manifests/";
    public string Manifests { get; } = BaseUrl + ManifestsFolderName;
}
