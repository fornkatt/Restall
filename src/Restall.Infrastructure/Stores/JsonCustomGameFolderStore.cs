// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Logging;
using Restall.Application.Interfaces.Driven;
using System.Text.Json;

namespace Restall.Infrastructure.Stores;

internal sealed partial class JsonCustomGameFolderStore : ICustomGameFolderStore
{
    private const string Filename = "custom-game-folders.json";

    private readonly ILogger<JsonCustomGameFolderStore> _logger;
    private readonly string _settingsDirectory;
    private readonly string _filePath;
    private readonly List<string> _folders;

    public JsonCustomGameFolderStore(
        ILogger<JsonCustomGameFolderStore> logger,
        string settingsDirectory,
        string legacySettingsDirectory)
    {
        _logger = logger;
        _settingsDirectory = settingsDirectory;
        _filePath = Path.Combine(settingsDirectory, Filename);

        var legacyFilePath = Path.Combine(legacySettingsDirectory, Filename);
        var needsLegacyFile = !File.Exists(_filePath) && File.Exists(legacyFilePath);

        if (needsLegacyFile && !TryCopyLegacyFile(legacyFilePath))
            _folders = LoadFolders(legacyFilePath);
        else
            _folders = LoadFolders(_filePath);
    }

    private bool TryCopyLegacyFile(string legacyFilePath)
    {
        var tempFilePath = _filePath + ".tmp";

        try
        {
            Directory.CreateDirectory(_settingsDirectory);
            File.Copy(legacyFilePath, tempFilePath, overwrite: true);
            File.Move(tempFilePath, _filePath);

            LogLegacyFileCopyComplete(legacyFilePath, _filePath);

            return true;
        }
        catch (UnauthorizedAccessException ex)
        {
            LogLegacyFileCopyFailure(legacyFilePath, _filePath, ex);

            return false;
        }
        catch (IOException ex)
        {
            LogLegacyFileCopyFailure(legacyFilePath, _filePath, ex);

            return false;
        }
    }

    private static List<string> LoadFolders(string filePath)
    {
        if (!File.Exists(filePath)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(filePath)) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public IReadOnlyCollection<string> GetFolders() => _folders;

    public void AddFolder(string path)
    {
        if (_folders.Contains(path)) return;
        _folders.Add(path);
        Directory.CreateDirectory(_settingsDirectory);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(_folders));
    }
}
