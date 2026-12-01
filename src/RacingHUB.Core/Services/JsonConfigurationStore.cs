using System.Text.Json;
using RacingHUB.Core.Abstractions;
using RacingHUB.Core.Catalog;
using RacingHUB.Core.Models;

namespace RacingHUB.Core.Services;

/// <summary>
/// Persists <see cref="HubConfiguration"/> as a lightweight JSON file in the user's application data folder.
/// </summary>
public sealed class JsonConfigurationStore : IConfigurationStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _filePath;

    public JsonConfigurationStore(string? customFilePath = null)
    {
        if (!string.IsNullOrWhiteSpace(customFilePath))
        {
            _filePath = customFilePath;
            return;
        }

        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _filePath = Path.Combine(appData, "RacingHUB", "config.json");
    }

    public async Task<HubConfiguration> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            HubConfiguration initial = DefaultSimulators.CreateInitialConfiguration();
            await SaveAsync(initial, cancellationToken).ConfigureAwait(false);
            return initial;
        }

        await using FileStream stream = File.OpenRead(_filePath);
        HubConfiguration? loaded = await JsonSerializer
            .DeserializeAsync<HubConfiguration>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);

        return loaded ?? DefaultSimulators.CreateInitialConfiguration();
    }

    public async Task SaveAsync(HubConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = $"{_filePath}.tmp";
        await using (FileStream stream = File.Create(tempPath))
        {
            await JsonSerializer
                .SerializeAsync(stream, configuration, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);
        }

        File.Move(tempPath, _filePath, overwrite: true);
    }
}
