namespace Pulseboard.audio;

internal sealed class FloatWavFileWriter : IDisposable
{
    private const int HeaderSize = 44;
    private readonly object _gate = new();
    private readonly FileStream _stream;
    private readonly BinaryWriter _writer;
    private readonly short _channels;
    private readonly int _sampleRate;
    private int _dataBytesWritten;
    private bool _disposed;

    public FloatWavFileWriter(string path, int sampleRate, int channels)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _sampleRate = sampleRate;
        _channels = checked((short)channels);
        _stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.Read);
        _writer = new BinaryWriter(_stream);
        WriteHeader(dataSize: 0);
    }

    public void Write(ReadOnlySpan<float> samples)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            foreach (var sample in samples)
            {
                _writer.Write(Math.Clamp(sample, -1f, 1f));
                _dataBytesWritten += sizeof(float);
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _stream.Seek(0, SeekOrigin.Begin);
            WriteHeader(_dataBytesWritten);
            _stream.Seek(0, SeekOrigin.End);
            _writer.Dispose();
            _stream.Dispose();
            _disposed = true;
        }
    }

    private void WriteHeader(int dataSize)
    {
        var blockAlign = (short)(_channels * sizeof(float));
        var byteRate = _sampleRate * blockAlign;

        _writer.Write("RIFF"u8);
        _writer.Write(36 + dataSize);
        _writer.Write("WAVE"u8);
        _writer.Write("fmt "u8);
        _writer.Write(16);
        _writer.Write((short)3);
        _writer.Write(_channels);
        _writer.Write(_sampleRate);
        _writer.Write(byteRate);
        _writer.Write(blockAlign);
        _writer.Write((short)32);
        _writer.Write("data"u8);
        _writer.Write(dataSize);
    }
}
