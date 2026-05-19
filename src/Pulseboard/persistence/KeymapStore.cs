using System.Text.Json;
using Pulseboard.shared;

namespace Pulseboard.persistence;

public sealed class KeymapStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public async Task SaveAsync(string path, KeymapDocument document, CancellationToken cancellationToken = default)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken);
    }

    public async Task<KeymapDocument> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(path);
        var loaded = await JsonSerializer.DeserializeAsync<KeymapDocument>(stream, JsonOptions, cancellationToken);
        return loaded ?? new KeymapDocument();
    }

    public async Task<string> SaveWithSoundsAsync(
        string outputDirectory,
        string keymapName,
        KeymapDocument document,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(outputDirectory);
        var soundsDir = Path.Combine(outputDirectory, "sounds");
        Directory.CreateDirectory(soundsDir);

        var copyMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in document.Keys.Where(k => !string.IsNullOrWhiteSpace(k.SoundRef)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var src = Path.GetFullPath(key.SoundRef!);
            if (!File.Exists(src))
            {
                continue;
            }

            if (!copyMap.TryGetValue(src, out var dst))
            {
                var fileName = Path.GetFileName(src);
                var dedupName = fileName;
                var tryIndex = 1;
                while (File.Exists(Path.Combine(soundsDir, dedupName)))
                {
                    var ext = Path.GetExtension(fileName);
                    var noExt = Path.GetFileNameWithoutExtension(fileName);
                    dedupName = $"{noExt}_{tryIndex++}{ext}";
                }

                dst = Path.Combine(soundsDir, dedupName);
                File.Copy(src, dst, overwrite: false);
                copyMap[src] = dst;
            }

            key.SoundRef = Path.Combine("sounds", Path.GetFileName(dst));
        }

        var portablePath = Path.Combine(outputDirectory, $"{keymapName}.keymap");
        await SaveAsync(portablePath, document, cancellationToken);
        return portablePath;
    }
}
