// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later


namespace Restall.Infrastructure.Tests.ParserTests.Common;

public static class SharedHeroic
{
    public static string ReadHeroicBlock(params string[] entries) =>
        "{" + string.Join(",", entries) + "}";

    public static string ReadInstalledBlockArray(string key, params string[] entries) =>
        ReadHeroicBlock($$"""{{key}}: [ {{string.Join(", ", entries)}} ]""");

    public static string LibraryEntry(string appName, string title) =>
        $$"""{ "app_name": "{{appName}}", "title": "{{title}}" }""";
    public static string EpicInstalledEntry(string appName, string installPath, bool isDlc = false)
        => $$"""
             "{{appName}}": { "app_name": "{{appName}}",
             "install_path": "{{installPath}}",
             "is_dlc": {{(isDlc ? "true" : "false")}} }
             """;
    public static string GOGInstalledEntry(string appName, string installPath, bool isDlc = false) =>
        $$"""{ "appName": "{{appName}}", "install_path": "{{installPath}}", "is_dlc": {{(isDlc ? "true" : "false")}} }""";
}

