// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Restall.Application.Common;
using Restall.Application.Common.Enums;
using Restall.Infrastructure.DTOs.Scanners;
using Restall.Infrastructure.Scanners.Common.Enums;
using System.Text;

namespace Restall.Infrastructure.Scanners.Parsers;

internal static class SteamAppInfoParser
{
    private const uint Version42Magic = 0x0756442A;
    private const int AppCountOffset = 16;
    private const int HeaderSize = 44;
    private const int DataOffsetAndSizeLength = 8;
    private const int FieldsBeforeTypeSize = 37;

    internal static Result<Dictionary<uint, SteamAppInfo>> AppInfoParser(Stream stream, IReadOnlySet<uint> appIds)
    {
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != Version42Magic)
                return Result<Dictionary<uint, SteamAppInfo>>.Error("Unknown appinfo version!",
                    ErrorType.VdfParseFailure);
            stream.Position = AppCountOffset;
            var appCount = reader.ReadUInt32();
            stream.Position = HeaderSize;
            var apps = new Dictionary<uint, SteamAppInfo>();
            for (int i = 0; i < appCount; i++)
            {
                var appId = reader.ReadUInt32();
                stream.Position += DataOffsetAndSizeLength;
                var summarySize = reader.ReadUInt32();
                var nextAppOffset = stream.Position + summarySize;
                if (appIds.Contains(appId))
                {
                    stream.Position += FieldsBeforeTypeSize;
                    apps[appId] = new SteamAppInfo((SteamAppType)reader.ReadUInt32());
                }

                stream.Position = nextAppOffset;
            }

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
