// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common.Enums;
using Restall.Infrastructure.Scanners.Common.Enums;
using Restall.Infrastructure.Scanners.Parsers;
using System.Text;
using ValveKeyValue;

namespace Restall.Infrastructure.Tests.ParserTests;

public class SteamAppInfoParserTests
{
    private const uint AppId = 1794680;


    [Fact]
    public void AppInfoParser_LaunchOptionsWithGaps_ReadsAll()
    {
        // Arrange
        using var stream = CreateAppInfo(SteamAppType.Game, AppData(
            ("0", LaunchOption("VampireSurvivors.exe", "windows")),
            ("3", LaunchOption("VampireSurvivors.exe", "linux"))));

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var launchOptions = result.Value![AppId].LaunchOptions;
        Assert.True(launchOptions.IsSuccess, launchOptions.Message);
        Assert.Equal(["windows", "linux"], launchOptions.Value.Select(option => option.OsList));
    }

    [Fact]
    public void AppInfoParser_OptionOwnsDlc_SetsOwnsDlc()
    {
        // Arrange
        using var stream = CreateAppInfo(SteamAppType.Game, AppData(
            ("0", LaunchOption("SonicFrontiers.exe", "windows")),
            ("1", LaunchOption("SonicFrontiersArtAndMusic.exe", "windows", ownsDlc: true))));

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var launchOptions = result.Value![AppId].LaunchOptions;
        Assert.True(launchOptions.IsSuccess, launchOptions.Message);
        Assert.Equal([false, true], launchOptions.Value.Select(option => option.OwnsDlc));
    }

    [Fact]
    public void AppInfoParser_NoLaunchSection_ReturnsEmptySuccess()
    {
        // Arrange
        using var stream = CreateAppInfo(SteamAppType.Game, KVObject.ListCollection());

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var launchOptions = result.Value![AppId].LaunchOptions;
        Assert.True(launchOptions.IsSuccess, launchOptions.Message);
        Assert.Empty(launchOptions.Value);
    }

    [Fact]
    public void AppInfoParser_OptionWithoutExecutable_SkipsIt()
    {
        // Arrange
        var option = KVObject.ListCollection();
        option.Add("type", "none");
        using var stream = CreateAppInfo(SteamAppType.Game, AppData(("0", option)));

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var launchOptions = result.Value![AppId].LaunchOptions;
        Assert.True(launchOptions.IsSuccess, launchOptions.Message);
        Assert.Empty(launchOptions.Value);
    }

    [Fact]
    public void AppInfoParser_LaunchDataDamaged_KeepsType()
    {
        // Arrange
        using var stream = CreateAppInfo(SteamAppType.Game, appData: null);

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var appInfo = result.Value![AppId];
        Assert.Equal(SteamAppType.Game, appInfo.Type);
        Assert.False(appInfo.LaunchOptions.IsSuccess);
    }

    [Fact]
    public void AppInfoParser_NotAGame_DoesNotReadLaunchOptions()
    {
        // Arrange
        using var stream = CreateAppInfo(SteamAppType.Tool, appData: null);

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.True(result.IsSuccess, result.Message);
        var appInfo = result.Value![AppId];
        Assert.Equal(SteamAppType.Tool, appInfo.Type);
        Assert.True(appInfo.LaunchOptions.IsSuccess, appInfo.LaunchOptions.Message);
        Assert.Empty(appInfo.LaunchOptions.Value);
    }

    [Fact]
    public void AppInfoParser_UnknownVersion_ReturnsError()
    {
        // Arrange
        using var stream = new MemoryStream(BitConverter.GetBytes(0x07564429u)); // version 41

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.VdfParseFailure, result.ErrorType);
    }

    [Fact]
    public void AppInfoParser_InvalidHeader_ReturnsError()
    {
        // Arrange
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(0x0756442Au); // version 42
            writer.Write(new byte[12]); // universe, shard index, shard count
            writer.Write(0u); // app count
            writer.Write(0u); // index size
            writer.Write(5u); // string count: 5 strings ...
            writer.Write(0u); // ... in a 0-byte string table
            writer.Write(new byte[12]); // data size, index CRC, header CRC
        }

        stream.Position = 0;

        // Act
        var result = SteamAppInfoParser.AppInfoParser(stream, new HashSet<uint> { AppId });

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.VdfParseFailure, result.ErrorType);
    }


    private static KVObject LaunchOption(string executable, string osList, bool ownsDlc = false)
    {
        var config = KVObject.ListCollection();
        config.Add("oslist", osList);
        if (ownsDlc)
            config.Add("ownsdlc", "2093240");

        var option = KVObject.ListCollection();
        option.Add("executable", executable);
        option.Add("type", "default");
        option.Add("config", config);
        return option;
    }

    private static KVObject AppData(params (string Key, KVObject Option)[] options)
    {
        var launch = KVObject.ListCollection();
        foreach (var (key, option) in options)
            launch.Add(key, option);

        var config = KVObject.ListCollection();
        config.Add("launch", launch);

        var root = KVObject.ListCollection();
        root.Add("config", config);
        return root;
    }

    private static MemoryStream CreateAppInfo(SteamAppType type, KVObject? appData)
    {
        // Data part: 20-byte hash + the app's binary data, keys go into the string table
        using var data = new MemoryStream();
        string[] strings = [];
        if (appData is not null)
        {
            var options = new KVSerializerOptions { StringTable = new StringTable() };
            data.Write(new byte[20]);
            KVSerializer.Create(KVSerializationFormat.KeyValues1Binary)
                .Serialize(data, new KVDocument(null, "appinfo", appData), options);
            strings = options.StringTable.ToArray();
        }

        using var stringTable = new MemoryStream();
        foreach (var value in strings)
        {
            stringTable.Write(Encoding.UTF8.GetBytes(value));
            stringTable.WriteByte(0);
        }

        const uint summarySize = 41; // 37 + type
        const uint indexSize = 16 + summarySize; // appId, offset, size, summary size + summary

        var file = new MemoryStream();
        using (var writer = new BinaryWriter(file, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(0x0756442Au); // version 42
            writer.Write(new byte[12]); // universe, shard index, shard count
            writer.Write(1u); // app count
            writer.Write(indexSize);
            writer.Write((uint)strings.Length); // string count
            writer.Write((uint)stringTable.Length); // string table size
            writer.Write(new byte[12]); // data size, index CRC, header CRC
            writer.Write(AppId);
            writer.Write(0u); // data offset
            writer.Write((uint)data.Length); // data size
            writer.Write(summarySize);
            writer.Write(new byte[37]);
            writer.Write((uint)type);
            writer.Write(stringTable.ToArray());
            writer.Write(data.ToArray());
        }

        file.Position = 0;
        return file;
    }
}
