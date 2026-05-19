using Pulseboard.audio;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

using SfAudioEngine = SoundFlow.Abstracts.AudioEngine;
using SfAudioFormat = SoundFlow.Structs.AudioFormat;

namespace Pulseboard.recording;

public sealed class RecorderService : IDisposable
{
    private readonly Pulseboard.audio.AudioEngine _outputEngine;
    private SfAudioEngine? _inputEngine;
    private AudioCaptureDevice? _inputCapture;
    private FloatWavFileWriter? _inputWriter;
    private bool _disposed;

    public RecorderService(Pulseboard.audio.AudioEngine outputEngine)
    {
        _outputEngine = outputEngine;
        _outputEngine.OutputRecordingState += (_, enabled) => OutputRecordingState?.Invoke(this, enabled);
    }

    public event EventHandler<float>? InputLevel;
    public event EventHandler<bool>? OutputRecordingState;

    public bool IsOutputRecording => _outputEngine.IsOutputRecording;

    public IReadOnlyList<string> ListInputDevices()
    {
        try
        {
            EnsureInputEngine();
            _inputEngine!.UpdateAudioDevicesInfo();
            return _inputEngine.CaptureDevices.Select(device => device.Name).ToList();
        }
        catch
        {
            return [];
        }
    }

    public void StartInputRecording(string outputPath, int deviceIndex, int channels)
    {
        StopInputRecording();
        EnsureInputEngine();

        var safeChannels = Math.Clamp(channels, 1, 2);
        var format = new SfAudioFormat
        {
            Format = SampleFormat.F32,
            Channels = safeChannels,
            Layout = safeChannels == 1 ? ChannelLayout.Mono : ChannelLayout.Stereo,
            SampleRate = 48000
        };

        _inputEngine!.UpdateAudioDevicesInfo();
        var device = ResolveCaptureDevice(deviceIndex);
        _inputCapture = _inputEngine.InitializeCaptureDevice(device, format);
        _inputWriter = new FloatWavFileWriter(outputPath, format.SampleRate, format.Channels);
        _inputCapture.OnAudioProcessed += OnInputAudioProcessed;
        _inputCapture.Start();
    }

    public void StopInputRecording()
    {
        if (_inputCapture is null)
        {
            return;
        }

        _inputCapture.OnAudioProcessed -= OnInputAudioProcessed;
        _inputCapture.Stop();
        _inputCapture.Dispose();
        _inputCapture = null;
        _inputWriter?.Dispose();
        _inputWriter = null;
    }

    public void ToggleOutputRecording(string outputPath)
    {
        _outputEngine.ToggleOutputRecording(outputPath);
    }

    public void StartOutputRecording(string outputPath)
    {
        _outputEngine.StartOutputRecording(outputPath);
    }

    public void StopOutputRecording()
    {
        _outputEngine.StopOutputRecording();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        StopInputRecording();
        StopOutputRecording();
        _inputEngine?.Dispose();
        _inputEngine = null;
        _disposed = true;
    }

    private void EnsureInputEngine()
    {
        if (_inputEngine is not null)
        {
            return;
        }

        _inputEngine = new MiniAudioEngine();
        _inputEngine.UpdateAudioDevicesInfo();
    }

    private DeviceInfo? ResolveCaptureDevice(int index)
    {
        if (_inputEngine is null)
        {
            return null;
        }

        var devices = _inputEngine.CaptureDevices;
        if (index >= 0 && index < devices.Length)
        {
            return devices[index];
        }

        var defaultDevice = devices.FirstOrDefault(device => device.IsDefault);
        if (!string.IsNullOrWhiteSpace(defaultDevice.Name))
        {
            return defaultDevice;
        }

        return devices.Length > 0 ? devices[0] : null;
    }

    private void OnInputAudioProcessed(Span<float> samples, Capability capability)
    {
        _inputWriter?.Write(samples);
        InputLevel?.Invoke(this, CalculateLevel(samples));
    }

    private static float CalculateLevel(ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty)
        {
            return 0;
        }

        double sum = 0;
        foreach (var sample in samples)
        {
            sum += sample * sample;
        }

        var rms = Math.Sqrt(sum / samples.Length);
        return (float)Math.Clamp(rms, 0, 1);
    }
}
