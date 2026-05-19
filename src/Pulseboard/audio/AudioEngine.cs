using System.Buffers;
using SoundFlow.Abstracts;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Providers;
using SoundFlow.Structs;
using Pulseboard.persistence;
using Pulseboard.shared;

using SfAudioEngine = SoundFlow.Abstracts.AudioEngine;
using SfAudioFormat = SoundFlow.Structs.AudioFormat;

namespace Pulseboard.audio;

public sealed class AudioEngine : IDisposable
{
    private readonly object _gate = new();
    private readonly Dictionary<string, CachedAsset> _assetByPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, List<RunningInstance>> _instancesByKey = [];
    private readonly Dictionary<Guid, RunningInstance> _instancesById = [];
    private readonly HashSet<int> _limitOnePlayConsumed = [];
    private readonly Random _rng = new();
    private readonly ActivityLogger _activityLogger;
    private readonly System.Timers.Timer _timer;

    private SfAudioEngine? _engine;
    private AudioPlaybackDevice? _output;
    private PulseboardMixerComponent? _mixer;
    private SfAudioFormat _format;
    private int _sampleRate = 48000;
    private double _masterVolume = 1;
    private bool _initialized;

    public AudioEngine(ActivityLogger activityLogger)
    {
        _activityLogger = activityLogger;
        _timer = new System.Timers.Timer(33);
        _timer.Elapsed += (_, _) => Poll();
    }

    public event EventHandler<IReadOnlyList<PlaybackInstance>>? PlaybackSnapshot;
    public event EventHandler<bool>? OutputRecordingState;

    public bool IsOutputRecording => _mixer?.IsRecording == true;

    public bool Initialize(AudioSettings settings)
    {
        lock (_gate)
        {
            if (_initialized)
            {
                return true;
            }

            try
            {
                _sampleRate = settings.SampleRate;
                _format = new SfAudioFormat
                {
                    Format = SampleFormat.F32,
                    Channels = 2,
                    Layout = ChannelLayout.Stereo,
                    SampleRate = settings.SampleRate
                };

                _engine = new MiniAudioEngine();
                _engine.RegisterCodecFactory(new FFmpegCodecFactory());
                _engine.UpdateAudioDevicesInfo();

                var device = ResolveOutputDevice(settings.OutputDeviceIndex);
                _output = _engine.InitializePlaybackDevice(device, _format);
                _mixer = new PulseboardMixerComponent(_engine, _format);
                _output.MasterMixer.AddComponent(_mixer);
                _output.Start();

                _initialized = true;
                _timer.Start();
                return true;
            }
            catch (Exception ex)
            {
                _ = _activityLogger.WriteAsync("audio_init_error", ex.Message);
                DisposeEngineOnly();
                return false;
            }
        }
    }

    public void SetMasterVolume(double value)
    {
        lock (_gate)
        {
            _masterVolume = Math.Clamp(value, 0, 4);
            foreach (var running in _instancesById.Values)
            {
                running.Provider.SetOutputVolume(running.BaseVolume * _masterVolume);
            }
        }
    }

    public IReadOnlyCollection<int> ConsumedLimitOnePlayKeys => _limitOnePlayConsumed;

    public void ResetLimitOnePlay()
    {
        lock (_gate)
        {
            _limitOnePlayConsumed.Clear();
        }
    }

    public async Task<AudioAsset?> LoadAssetAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = Path.GetFullPath(path);
        lock (_gate)
        {
            if (_assetByPath.TryGetValue(fullPath, out var cached))
            {
                return cached.ToPublicAsset();
            }
        }

        return await Task.Run(() =>
        {
            lock (_gate)
            {
                if (_assetByPath.TryGetValue(fullPath, out var existing))
                {
                    return existing.ToPublicAsset();
                }
            }

            if (!File.Exists(fullPath))
            {
                return null;
            }

            var floats = DecodeToStereoFloat(fullPath);
            if (floats.Length == 0)
            {
                return null;
            }

            var duration = floats.Length / (double)(_sampleRate * 2);
            var cached = new CachedAsset(fullPath, Path.GetFileName(fullPath), _sampleRate, floats, duration);

            lock (_gate)
            {
                _assetByPath[fullPath] = cached;
            }

            return cached.ToPublicAsset();
        }, cancellationToken);
    }

    public async Task TriggerKeyDownAsync(KeyBindingConfig key, bool shiftPressed, CancellationToken cancellationToken = default)
    {
        if (!_initialized)
        {
            return;
        }

        var mode = shiftPressed ? key.ShiftKeyMode : key.KeyMode;
        if (key.LimitOnePlay && _limitOnePlayConsumed.Contains(key.KeyCode))
        {
            return;
        }

        if (mode == KeyMode.Kill)
        {
            KillKey(key.KeyCode);
            return;
        }

        if (mode == KeyMode.Restart)
        {
            KillKey(key.KeyCode);
            await StartPlaybackAsync(key, cancellationToken);
            return;
        }

        if (mode == KeyMode.Mute)
        {
            ToggleMuteKey(key.KeyCode);
            return;
        }

        if (mode == KeyMode.Pause)
        {
            TogglePauseKey(key.KeyCode);
            return;
        }

        if (mode == KeyMode.Fade)
        {
            if (HasRunningKey(key.KeyCode))
            {
                FadeOutKey(key.KeyCode, key.Fade.FadeOutMs);
            }
            else
            {
                await StartPlaybackAsync(key, cancellationToken, withFadeIn: true);
            }

            return;
        }

        if (mode is KeyMode.KillHold or KeyMode.FadeHold or KeyMode.MuteHold or KeyMode.PauseHold)
        {
            await StartPlaybackAsync(key, cancellationToken, withFadeIn: mode == KeyMode.FadeHold);
            return;
        }

        await StartPlaybackAsync(key, cancellationToken);
    }

    public void TriggerKeyUp(KeyBindingConfig key, bool shiftPressed)
    {
        var mode = shiftPressed ? key.ShiftKeyMode : key.KeyMode;
        switch (mode)
        {
            case KeyMode.KillHold:
                KillKey(key.KeyCode);
                break;
            case KeyMode.FadeHold:
                FadeOutKey(key.KeyCode, key.Fade.FadeOutMs);
                break;
            case KeyMode.MuteHold:
                SetMuteHold(key.KeyCode, false);
                break;
            case KeyMode.PauseHold:
                SetPauseHold(key.KeyCode, true);
                break;
        }
    }

    public void AllKill(bool includeHighest = true)
    {
        lock (_gate)
        {
            foreach (var running in _instancesById.Values.ToArray())
            {
                if (!includeHighest && running.Key.Priority == ChannelPriority.Highest)
                {
                    continue;
                }

                StopAndRemove(running.Instance.Id);
            }
        }
    }

    public void FadeOutAll(double fadeMs)
    {
        lock (_gate)
        {
            foreach (var running in _instancesById.Values)
            {
                running.Provider.BeginFadeOut(fadeMs);
                running.IsFading = true;
            }
        }
    }

    public void KillLowerPriority()
    {
        lock (_gate)
        {
            foreach (var running in _instancesById.Values.ToArray())
            {
                if (running.Key.Priority is ChannelPriority.Normal or ChannelPriority.AutoKill)
                {
                    StopAndRemove(running.Instance.Id);
                }
            }
        }
    }

    public void Seek(Guid playbackId, double normalizedPosition)
    {
        lock (_gate)
        {
            if (_instancesById.TryGetValue(playbackId, out var running))
            {
                running.Provider.SeekNormalized(normalizedPosition);
            }
        }
    }

    public void KillPlayback(Guid id)
    {
        lock (_gate)
        {
            if (!_instancesById.TryGetValue(id, out var running))
            {
                return;
            }

            StopAndRemove(id);
            _ = _activityLogger.WriteAsync("sound_kill", $"{running.Key.KeyName}\t{running.Instance.SoundName}");
        }
    }

    public void KillKey(int keyCode)
    {
        lock (_gate)
        {
            if (!_instancesByKey.TryGetValue(keyCode, out var list))
            {
                return;
            }

            foreach (var running in list.ToArray())
            {
                StopAndRemove(running.Instance.Id);
                _ = _activityLogger.WriteAsync("sound_kill", $"{running.Key.KeyName}\t{running.Instance.SoundName}");
            }
        }
    }

    public void ToggleOutputRecording(string outputPath)
    {
        if (IsOutputRecording)
        {
            StopOutputRecording();
        }
        else
        {
            StartOutputRecording(outputPath);
        }
    }

    public void StartOutputRecording(string outputPath)
    {
        lock (_gate)
        {
            if (_mixer is null)
            {
                return;
            }

            _mixer.StartRecording(outputPath, _sampleRate);
            OutputRecordingState?.Invoke(this, true);
        }
    }

    public void StopOutputRecording()
    {
        lock (_gate)
        {
            _mixer?.StopRecording();
            OutputRecordingState?.Invoke(this, false);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _timer.Stop();
            _timer.Dispose();

            foreach (var running in _instancesById.Values.ToArray())
            {
                running.Provider.StopNow();
            }

            _instancesById.Clear();
            _instancesByKey.Clear();
            _assetByPath.Clear();
            DisposeEngineOnly();
        }
    }

    private async Task StartPlaybackAsync(KeyBindingConfig key, CancellationToken cancellationToken, bool withFadeIn = false)
    {
        if (string.IsNullOrWhiteSpace(key.SoundRef))
        {
            return;
        }

        var asset = await LoadAssetAsync(key.SoundRef, cancellationToken);
        if (asset is null)
        {
            return;
        }

        lock (_gate)
        {
            if (!_assetByPath.TryGetValue(asset.FilePath, out var cached) || _mixer is null)
            {
                return;
            }

            HandlePriorityRulesOnTrigger(key);

            var randomVolume = RandomInRange(key.Effects.Randomization.Volume, 1);
            var randomPan = RandomInRange(key.Effects.Randomization.Pan, 0);
            var randomSpeed = RandomInRange(key.Effects.Randomization.SpeedPitch, 1);

            var baseVolume = Math.Clamp(key.Effects.Volume * randomVolume, 0, 8);
            var pan = Math.Clamp(key.Effects.Pan + randomPan, -1, 1);
            var speed = Math.Clamp(key.Effects.SpeedPitch * randomSpeed, 0.25, 4);

            var totalFrames = cached.Data.Length / 2;
            var startFrame = Math.Clamp((int)key.Offsets.StartOffsetSamples, 0, Math.Max(0, totalFrames - 1));
            var endFrame = key.Offsets.EndOffsetSamples > 0
                ? Math.Clamp((int)key.Offsets.EndOffsetSamples, startFrame + 1, totalFrames)
                : totalFrames;

            var provider = new KeyVoiceProvider(
                cached.Data,
                cached.SampleRate,
                startFrame,
                endFrame,
                key.Loop,
                speed,
                pan);

            provider.SetOutputVolume(baseVolume * _masterVolume);
            if (withFadeIn && key.Fade.FadeInMs > 0)
            {
                provider.BeginFadeIn(key.Fade.FadeInMs);
            }

            _mixer.AddVoice(provider);

            var instance = new PlaybackInstance
            {
                Id = Guid.NewGuid(),
                KeyCode = key.KeyCode,
                ChannelHandle = 0,
                SoundName = cached.Name,
                StartedAtUtc = DateTime.UtcNow,
                IsLooping = key.Loop,
                DurationSec = (endFrame - startFrame) / (double)cached.SampleRate
            };

            var running = new RunningInstance
            {
                Instance = instance,
                Key = key,
                Provider = provider,
                BaseVolume = baseVolume
            };

            if (!_instancesByKey.TryGetValue(key.KeyCode, out var list))
            {
                list = [];
                _instancesByKey[key.KeyCode] = list;
            }

            list.Add(running);
            _instancesById[instance.Id] = running;

            if (key.LimitOnePlay)
            {
                _limitOnePlayConsumed.Add(key.KeyCode);
            }

            _ = _activityLogger.WriteAsync("sound_start", $"{key.KeyName}\t{cached.Name}");
        }
    }

    private void ToggleMuteKey(int keyCode)
    {
        lock (_gate)
        {
            if (!_instancesByKey.TryGetValue(keyCode, out var list))
            {
                return;
            }

            foreach (var running in list)
            {
                running.Instance.IsMuted = !running.Instance.IsMuted;
                running.Provider.IsMuted = running.Instance.IsMuted;
            }
        }
    }

    private void SetMuteHold(int keyCode, bool muted)
    {
        lock (_gate)
        {
            if (!_instancesByKey.TryGetValue(keyCode, out var list))
            {
                return;
            }

            foreach (var running in list)
            {
                running.Instance.IsMuted = muted;
                running.Provider.IsMuted = muted;
            }
        }
    }

    private void TogglePauseKey(int keyCode)
    {
        lock (_gate)
        {
            if (!_instancesByKey.TryGetValue(keyCode, out var list))
            {
                return;
            }

            foreach (var running in list)
            {
                running.Instance.IsPaused = !running.Instance.IsPaused;
                running.Provider.IsPaused = running.Instance.IsPaused;
            }
        }
    }

    private void SetPauseHold(int keyCode, bool paused)
    {
        lock (_gate)
        {
            if (!_instancesByKey.TryGetValue(keyCode, out var list))
            {
                return;
            }

            foreach (var running in list)
            {
                running.Instance.IsPaused = paused;
                running.Provider.IsPaused = paused;
            }
        }
    }

    private void FadeOutKey(int keyCode, double fadeMs)
    {
        lock (_gate)
        {
            if (!_instancesByKey.TryGetValue(keyCode, out var list))
            {
                return;
            }

            foreach (var running in list)
            {
                running.Provider.BeginFadeOut(fadeMs);
                running.IsFading = true;
            }
        }
    }

    private bool HasRunningKey(int keyCode)
    {
        lock (_gate)
        {
            return _instancesByKey.TryGetValue(keyCode, out var list) && list.Count > 0;
        }
    }

    private void HandlePriorityRulesOnTrigger(KeyBindingConfig incoming)
    {
        foreach (var running in _instancesById.Values.ToArray())
        {
            if (running.Key.Priority == ChannelPriority.AutoKill && running.Key.KeyCode != incoming.KeyCode)
            {
                StopAndRemove(running.Instance.Id);
                continue;
            }

            if (running.Key.Priority == ChannelPriority.AutoFade && running.Key.KeyCode != incoming.KeyCode)
            {
                running.Provider.BeginFadeOut(120);
                running.IsFading = true;
                continue;
            }

            if (incoming.AutoKillGroup.HasValue &&
                running.Key.AutoKillGroup.HasValue &&
                incoming.AutoKillGroup == running.Key.AutoKillGroup &&
                running.Key.KeyCode != incoming.KeyCode)
            {
                StopAndRemove(running.Instance.Id);
            }
        }
    }

    private void Poll()
    {
        List<PlaybackInstance> snapshot;
        lock (_gate)
        {
            foreach (var running in _instancesById.Values.ToArray())
            {
                if (running.Provider.IsFinished)
                {
                    StopAndRemove(running.Instance.Id);
                    _ = _activityLogger.WriteAsync("sound_stop", $"{running.Key.KeyName}\t{running.Instance.SoundName}");
                    continue;
                }

                running.Instance.IsPaused = running.Provider.IsPaused;
                running.Instance.IsMuted = running.Provider.IsMuted;
                running.Instance.IsLooping = running.Provider.IsLooping;
            }

            snapshot = _instancesById.Values.Select(v => v.Instance).ToList();
        }

        PlaybackSnapshot?.Invoke(this, snapshot);
    }

    private void StopAndRemove(Guid id)
    {
        if (!_instancesById.TryGetValue(id, out var running))
        {
            return;
        }

        running.Provider.StopNow();
        _mixer?.RemoveVoice(running.Provider);
        _instancesById.Remove(id);

        if (_instancesByKey.TryGetValue(running.Key.KeyCode, out var list))
        {
            list.Remove(running);
            if (list.Count == 0)
            {
                _instancesByKey.Remove(running.Key.KeyCode);
            }
        }
    }

    private float[] DecodeToStereoFloat(string fullPath)
    {
        var engine = _engine ?? throw new InvalidOperationException("Audio engine is not initialized.");
        using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var provider = new AssetDataProvider(engine, _format, stream);
        var buffer = new float[Math.Max(_sampleRate * 2, 4096)];
        var data = new List<float>(provider.Length > 0 ? provider.Length : buffer.Length * 4);
        int read;
        while ((read = provider.ReadBytes(buffer)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                data.Add(buffer[i]);
            }
        }

        return data.ToArray();
    }

    private DeviceInfo? ResolveOutputDevice(int index)
    {
        if (_engine is null)
        {
            return null;
        }

        var devices = _engine.PlaybackDevices;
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

    private double RandomInRange(RandomRange range, double fallback)
    {
        if (range.Min == range.Max)
        {
            return range.Min;
        }

        if (range.Min > range.Max)
        {
            return fallback;
        }

        return range.Min + (_rng.NextDouble() * (range.Max - range.Min));
    }

    private void DisposeEngineOnly()
    {
        _mixer?.StopRecording();
        _mixer?.Dispose();
        _mixer = null;

        _output?.Stop();
        _output?.Dispose();
        _output = null;

        _engine?.Dispose();
        _engine = null;
        _initialized = false;
    }

    private sealed record CachedAsset(string FilePath, string Name, int SampleRate, float[] Data, double DurationSec)
    {
        public AudioAsset ToPublicAsset() => new()
        {
            FilePath = FilePath,
            Name = Name,
            SampleHandle = 0,
            SampleRate = SampleRate,
            DurationSec = DurationSec
        };
    }

    private sealed class RunningInstance
    {
        public required PlaybackInstance Instance { get; init; }
        public required KeyBindingConfig Key { get; init; }
        public required KeyVoiceProvider Provider { get; init; }
        public required double BaseVolume { get; init; }
        public bool IsFading { get; set; }
    }

    private sealed class PulseboardMixerComponent : SoundComponent
    {
        private readonly object _voiceGate = new();
        private readonly object _recordingGate = new();
        private List<KeyVoiceProvider> _voices = [];
        private FloatWavFileWriter? _outputWriter;

        public PulseboardMixerComponent(SfAudioEngine engine, SfAudioFormat format) : base(engine, format)
        {
        }

        public override string Name { get; set; } = "Pulseboard Mixer";

        public bool IsRecording => _outputWriter is not null;

        public void AddVoice(KeyVoiceProvider voice)
        {
            lock (_voiceGate)
            {
                if (_voices.Contains(voice))
                {
                    return;
                }

                _voices = [.._voices, voice];
            }
        }

        public void RemoveVoice(KeyVoiceProvider voice)
        {
            lock (_voiceGate)
            {
                if (!_voices.Contains(voice))
                {
                    return;
                }

                _voices = _voices.Where(v => !ReferenceEquals(v, voice)).ToList();
            }
        }

        public void StartRecording(string path, int sampleRate)
        {
            lock (_recordingGate)
            {
                _outputWriter?.Dispose();
                _outputWriter = new FloatWavFileWriter(path, sampleRate, Format.Channels);
            }
        }

        public void StopRecording()
        {
            lock (_recordingGate)
            {
                _outputWriter?.Dispose();
                _outputWriter = null;
            }
        }

        protected override void GenerateAudio(Span<float> buffer, int channels)
        {
            buffer.Clear();
            KeyVoiceProvider[] voices;
            lock (_voiceGate)
            {
                voices = [.._voices];
            }

            var rented = ArrayPool<float>.Shared.Rent(buffer.Length);
            try
            {
                var temp = rented.AsSpan(0, buffer.Length);
                foreach (var voice in voices)
                {
                    temp.Clear();
                    var read = voice.Read(temp, channels);
                    for (var i = 0; i < read; i++)
                    {
                        buffer[i] += temp[i];
                    }
                }
            }
            finally
            {
                ArrayPool<float>.Shared.Return(rented);
            }

            FloatWavFileWriter? writer;
            lock (_recordingGate)
            {
                writer = _outputWriter;
            }

            writer?.Write(buffer);
        }

        public override void Dispose()
        {
            StopRecording();
            base.Dispose();
        }
    }

    private sealed class KeyVoiceProvider
    {
        private readonly float[] _source;
        private readonly int _sampleRate;
        private readonly int _startFrame;
        private readonly int _endFrame;
        private readonly object _stateGate = new();
        private readonly float _leftPanGain;
        private readonly float _rightPanGain;

        private double _positionFrame;
        private double _playbackRate;
        private double _volume = 1;

        private int _fadeInFramesTotal;
        private int _fadeInFramesDone;
        private int _fadeOutFramesTotal;
        private int _fadeOutFramesDone;

        public KeyVoiceProvider(
            float[] source,
            int sampleRate,
            int startFrame,
            int endFrame,
            bool loop,
            double playbackRate,
            double pan)
        {
            _source = source;
            _sampleRate = sampleRate;
            _startFrame = startFrame;
            _endFrame = Math.Max(startFrame + 1, endFrame);
            _positionFrame = startFrame;
            _playbackRate = playbackRate;
            IsLooping = loop;

            var angle = (Math.Clamp(pan, -1, 1) + 1) * (Math.PI / 4.0);
            _leftPanGain = (float)Math.Cos(angle);
            _rightPanGain = (float)Math.Sin(angle);
        }

        public bool IsPaused { get; set; }
        public bool IsMuted { get; set; }
        public bool IsLooping { get; }
        public bool IsFinished { get; private set; }

        public int Read(Span<float> buffer, int channels)
        {
            lock (_stateGate)
            {
                if (IsFinished || channels <= 0)
                {
                    return 0;
                }

                var written = 0;
                var frameCount = buffer.Length / channels;
                for (var i = 0; i < frameCount; i++)
                {
                    if (IsFinished)
                    {
                        break;
                    }

                    if (IsPaused)
                    {
                        WriteFrame(buffer, written, channels, 0, 0);
                        written += channels;
                        continue;
                    }

                    if (_positionFrame >= _endFrame)
                    {
                        if (IsLooping)
                        {
                            _positionFrame = _startFrame;
                        }
                        else
                        {
                            IsFinished = true;
                            break;
                        }
                    }

                    var left = SampleAt((int)_positionFrame, 0);
                    var right = SampleAt((int)_positionFrame, 1);
                    _positionFrame += _playbackRate;

                    var gain = IsMuted ? 0 : _volume;
                    if (_fadeInFramesTotal > 0 && _fadeInFramesDone < _fadeInFramesTotal)
                    {
                        gain *= (double)_fadeInFramesDone / _fadeInFramesTotal;
                        _fadeInFramesDone++;
                    }

                    if (_fadeOutFramesTotal > 0)
                    {
                        var remain = Math.Max(0, _fadeOutFramesTotal - _fadeOutFramesDone);
                        gain *= (double)remain / _fadeOutFramesTotal;
                        _fadeOutFramesDone++;
                        if (_fadeOutFramesDone >= _fadeOutFramesTotal)
                        {
                            IsFinished = true;
                        }
                    }

                    WriteFrame(
                        buffer,
                        written,
                        channels,
                        (float)(left * gain * _leftPanGain),
                        (float)(right * gain * _rightPanGain));
                    written += channels;
                }

                return written;
            }
        }

        public void SetOutputVolume(double volume)
        {
            lock (_stateGate)
            {
                _volume = Math.Clamp(volume, 0, 8);
            }
        }

        public void BeginFadeIn(double ms)
        {
            lock (_stateGate)
            {
                _fadeInFramesTotal = Math.Max(1, (int)(_sampleRate * (ms / 1000.0)));
                _fadeInFramesDone = 0;
            }
        }

        public void BeginFadeOut(double ms)
        {
            lock (_stateGate)
            {
                _fadeOutFramesTotal = Math.Max(1, (int)(_sampleRate * (ms / 1000.0)));
                _fadeOutFramesDone = 0;
            }
        }

        public void SeekNormalized(double normalized)
        {
            lock (_stateGate)
            {
                var span = _endFrame - _startFrame;
                _positionFrame = _startFrame + (Math.Clamp(normalized, 0, 1) * span);
            }
        }

        public void StopNow()
        {
            lock (_stateGate)
            {
                IsFinished = true;
            }
        }

        private float SampleAt(int frame, int channel)
        {
            var index = (frame * 2) + channel;
            if (index < 0 || index >= _source.Length)
            {
                return 0;
            }

            return _source[index];
        }

        private static void WriteFrame(Span<float> buffer, int offset, int channels, float left, float right)
        {
            if (channels == 1)
            {
                buffer[offset] = (left + right) * 0.5f;
                return;
            }

            buffer[offset] = left;
            buffer[offset + 1] = right;
            for (var channel = 2; channel < channels; channel++)
            {
                buffer[offset + channel] = 0;
            }
        }
    }
}

