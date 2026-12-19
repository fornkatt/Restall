// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs.Scanners;
using System.Xml;
using System.Xml.Linq;

namespace Restall.Infrastructure.Scanners.Parsers;

internal static class MicrosoftGameConfigParser
{
    internal static Result<MicrosoftGameConfig> ConfigParser(string xml)
    {
        try
        {
            var root = XDocument.Parse(xml).Root!;
            var ns = root.Name.Namespace;
            var name = root.Element(ns + "ShellVisuals")?.Attribute("DefaultDisplayName")?.Value;
            var storeId = root.Element(ns + "StoreId")?.Value;
            return Result<MicrosoftGameConfig>.Success(new MicrosoftGameConfig(
                name ?? string.Empty,
                string.IsNullOrWhiteSpace(storeId)
                    ? null
                    : storeId));
        }
        catch (XmlException ex)
        {
            return Result<MicrosoftGameConfig>.Error("Could not parse MicrosoftGame.config",
                ErrorType.XmlParseFailure, ex);
        }
    }
}
