using System.Text.Json;

namespace Pulseboard.persistence;

public sealed class ActivityLogger
{
    private readonly string _textLogPath;
    private readonly string _jsonLogPath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public ActivityLogger(string rootPath)
    {
        var logDir = Path.Combine(rootPath, "logs");
        Directory.CreateDirectory(logDir);
        _textLogPath = Path.Combine(logDir, "activity.log");
        _jsonLogPath = Path.Combine(logDir, "activity.jsonl");
    }

    public string LogDirectory => Path.GetDirectoryName(_textLogPath)!;

    public async Task WriteAsync(string eventName, string details)
    {
        var now = DateTimeOffset.Now;
        var line = $"{now:O}\t{eventName}\t{details}{Environment.NewLine}";
        var json = JsonSerializer.Serialize(new
        {
            ts = now,
            evt = eventName,
            details
        }) + Environment.NewLine;

        await _lock.WaitAsync();
        try
        {
            await File.AppendAllTextAsync(_textLogPath, line);
            await File.AppendAllTextAsync(_jsonLogPath, json);
        }
        finally
        {
            _lock.Release();
        }
    }
}
