// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.DTOs.ManifestDTOs;
using Restall.Application.Helpers;

namespace Restall.Application.Stores;

public sealed class GameManifestCatalog
{
    private NonGameRules _nonGameRules = NonGameFilter.Default;
    private NonGameExecutableRules _nonGameExecutableRules = GameExecutableFilter.Default;
    private PreferredExeFolderRules _preferredExeFolderRules = PreferredExeFolders.Default;

    public NonGameRules NonGameRules => _nonGameRules;
    public NonGameExecutableRules NonGameExecutableRules => _nonGameExecutableRules;
    public PreferredExeFolderRules PreferredExeFolderRules => _preferredExeFolderRules;

    public void LoadNonGameRules(NonGameRules rules) => _nonGameRules = rules;
    public void LoadNonGameExecutableRules(NonGameExecutableRules rules) => _nonGameExecutableRules = rules;
    public void LoadPreferredExeFolderRules(PreferredExeFolderRules rules) => _preferredExeFolderRules = rules;
}
