using System.Text.Json;
using Pulseboard.shared;

namespace Pulseboard.persistence;

public sealed class PreferencesStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    private readonly string _path;

    public PreferencesStore(string appDataRoot)
    {
        Directory.CreateDirectory(appDataRoot);
        _path = Path.Combine(appDataRoot, "preferences.json");
    }

    public async Task<GlobalSettings> LoadAsync()
    {
        if (!File.Exists(_path))
        {
            return new GlobalSettings();
        }

        await using var stream = File.OpenRead(_path);
        var loaded = await JsonSerializer.DeserializeAsync<GlobalSettings>(stream, JsonOptions);
        return loaded ?? new GlobalSettings();
    }

    public async Task SaveAsync(GlobalSettings settings)
    {
        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions);
    }
}
