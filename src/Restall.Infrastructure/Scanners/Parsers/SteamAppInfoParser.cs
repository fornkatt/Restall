// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Scanners.Common.Enums;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ValveKeyValue;

namespace Restall.Infrastructure.Scanners.Parsers;

internal static class SteamAppInfoParser
{
    private const uint Version42Magic = 0x0756442A;
    private const int AppCountOffset = 16;
    private const int HeaderSize = 44;
    private const int FieldsBeforeTypeSize = 37;
    private const int BinaryHashSize = 20;

    private sealed record AppInfoHeader(uint AppCount, uint IndexSize, uint StringCount, uint StringTableSize);

    private sealed record IndexEntry(SteamAppType Type, uint DataOffset);

    internal static Result<Dictionary<uint, SteamAppInfo>> AppInfoParser(Stream stream, IReadOnlySet<uint> appIds)
    {
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != Version42Magic)
                return Result<Dictionary<uint, SteamAppInfo>>.Error("Unknown appinfo version!",
                    ErrorType.VdfParseFailure);

            var header = ReadHeader(reader);
            if (header.StringCount > header.StringTableSize)
                return Result<Dictionary<uint, SteamAppInfo>>.Error("Invalid appinfo header",
                    ErrorType.VdfParseFailure);

            var entries = ReadIndex(reader, header.AppCount, appIds);
            var stringTable = ReadStringTable(reader, header);
            var dataStart = HeaderSize + header.IndexSize + header.StringTableSize;
            var apps = entries.ToDictionary(entry => entry.Key, entry => new SteamAppInfo(entry.Value.Type,
                entry.Value.Type is SteamAppType.Game
                    ? ReadLaunchOptions(reader, dataStart, entry.Value, stringTable)
                    : Result<ImmutableArray<SteamLaunchOption>>.Success([])));

            return Result<Dictionary<uint, SteamAppInfo>>.Success(apps);
        }
        catch (EndOfStreamException ex)
        {
            return Result<Dictionary<uint, SteamAppInfo>>.Error("Could not parse appinfo.vdf",
                ErrorType.VdfParseFailure, ex);
        }
        catch (IOException ex)
        {
            return Result<Dictionary<uint, SteamAppInfo>>.Error("Could not read appinfo.vdf", ErrorType.FileSystemError,
                ex);
        }
    }

    private static AppInfoHeader ReadHeader(BinaryReader reader)
    {
        reader.BaseStream.Position = AppCountOffset;
        var appCount = reader.ReadUInt32();
        var indexSize = reader.ReadUInt32();
        var stringCount = reader.ReadUInt32();
        var stringTableSize = reader.ReadUInt32();
        reader.BaseStream.Position = HeaderSize;

        return new AppInfoHeader(appCount, indexSize, stringCount, stringTableSize);
    }

    private static Dictionary<uint, IndexEntry> ReadIndex(BinaryReader reader, uint appCount, IReadOnlySet<uint> appIds)
    {
        var entries = new Dictionary<uint, IndexEntry>();
        for (int i = 0; i < appCount; i++)
        {
            var appId = reader.ReadUInt32();
            var dataOffset = reader.ReadUInt32();
            reader.ReadUInt32();
            var summarySize = reader.ReadUInt32();
            var nextEntry = reader.BaseStream.Position + summarySize;
            if (appIds.Contains(appId))
            {
                reader.BaseStream.Position += FieldsBeforeTypeSize;
                entries[appId] = new IndexEntry((SteamAppType)reader.ReadUInt32(), dataOffset);
            }

            reader.BaseStream.Position = nextEntry;
        }

        return entries;
    }

    private static StringTable ReadStringTable(BinaryReader reader, AppInfoHeader header)
    {
        reader.BaseStream.Position = HeaderSize + header.IndexSize;
        var strings = new string[header.StringCount];
        for (int i = 0; i < strings.Length; i++)
        {
            strings[i] = ReadNullTerminatedString(reader);
        }

        return new StringTable(strings);
    }

    private static string ReadNullTerminatedString(BinaryReader reader)
    {
        var bytes = new List<byte>();
        byte current;
        while ((current = reader.ReadByte()) != 0)
            bytes.Add(current);

        return Encoding.UTF8.GetString([.. bytes]);
    }

    private static Result<ImmutableArray<SteamLaunchOption>> ReadLaunchOptions(BinaryReader reader, long dataStart,
        IndexEntry entry, StringTable stringTable)
    {
        try
        {
            reader.BaseStream.Position = dataStart + entry.DataOffset + BinaryHashSize;
            var serializer = KVSerializer.Create(KVSerializationFormat.KeyValues1Binary);

            var data = serializer.Deserialize(reader.BaseStream, new KVSerializerOptions { StringTable = stringTable })
                .Root;
            if (!data.TryGetValue("config", out var config) || !config.TryGetValue("launch", out var launch))
                return Result<ImmutableArray<SteamLaunchOption>>.Success([]);

            List<SteamLaunchOption> launchOptions = [];
            foreach (var (_, option) in launch)
            {
                if (!option.TryGetValue("executable", out var executable)) continue;
                option.TryGetValue("config", out var optionConfig);
                launchOptions.Add(new SteamLaunchOption(
                    executable.ToString(CultureInfo.InvariantCulture),
                    GetString(option, "workingdir"),
                    GetString(option, "type"),
                    GetString(optionConfig, "oslist"),
                    optionConfig?.ContainsKey("ownsdlc") ?? false));
            }

            return Result<ImmutableArray<SteamLaunchOption>>.Success([.. launchOptions]);
        }
        catch (KeyValueException ex)
        {
            return Result<ImmutableArray<SteamLaunchOption>>.Error("Could not parse launch options",
                ErrorType.VdfParseFailure, ex);
        }
        catch (EndOfStreamException ex)
        {
            return Result<ImmutableArray<SteamLaunchOption>>.Error("Could not parse launch options",
                ErrorType.VdfParseFailure, ex);
        }
    }

    private static string? GetString(KVObject? parent, string key) =>
        parent is not null && parent.TryGetValue(key, out var value)
            ? value.ToString(CultureInfo.InvariantCulture)
            : null;

    internal static uint GetShardIndex(uint appId)
    {
        var hash = appId;
        hash ^= hash >> 16;
        hash *= 0x85EBCA6B;
        hash ^= hash >> 13;
        hash *= 0xC2B2AE35;
        hash ^= hash >> 16;
        return hash & 0xFF;
    }
}
