using System.Text.Json.Serialization;

namespace Pulseboard.shared;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum KeyMode
{
    Sustain,
    Restart,
    Kill,
    KillHold,
    Fade,
    FadeHold,
    Mute,
    MuteHold,
    Pause,
    PauseHold
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FadeCurve
{
    Linear,
    Exponential
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ChannelPriority
{
    Normal,
    High,
    Highest,
    AutoFade,
    AutoKill
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueueMode
{
    Sequential,
    Simultaneous,
    StepThrough
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PlaylistAdvanceMode
{
    Auto,
    ManualStep
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PlaybackVisualState
{
    Empty,
    Assigned,
    Playing,
    Looping,
    Paused,
    MidiAssigned,
    Playlist,
    Spent
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DetailViewMode
{
    Detailed,
    Info,
    Simple
}

public sealed class FadeSettings
{
    public double FadeInMs { get; set; } = 15;
    public double FadeOutMs { get; set; } = 45;
    public FadeCurve Curve { get; set; } = FadeCurve.Linear;
    public bool FadeOutToEnd { get; set; }
    public bool FadeToPause { get; set; }
}

public sealed class OffsetSettings
{
    public long StartOffsetSamples { get; set; }
    public long EndOffsetSamples { get; set; }
}

public sealed class EqualizerSettings
{
    public double LowDb { get; set; }
    public double MidDb { get; set; }
    public double HighDb { get; set; }
}

public sealed class FilterSettings
{
    public double LowpassHz { get; set; } = 20000;
    public double HighpassHz { get; set; } = 20;
    public EqualizerSettings Eq { get; set; } = new();
}

public sealed class DistortionSettings
{
    public double Drive { get; set; }
    public double WetMix { get; set; }
}

public sealed class RingModSettings
{
    public double FrequencyHz { get; set; } = 30;
    public double WetMix { get; set; }
}

public sealed class ReverbSettings
{
    public string PresetId { get; set; } = "small-room";
    public string? ImpulseResponsePath { get; set; }
    public double WetMix { get; set; } = 0.25;
}

public sealed class RandomRange
{
    public double Min { get; set; }
    public double Max { get; set; }
}

public sealed class EffectRandomization
{
    public RandomRange Volume { get; set; } = new() { Min = 1, Max = 1 };
    public RandomRange Pan { get; set; } = new() { Min = 0, Max = 0 };
    public RandomRange SpeedPitch { get; set; } = new() { Min = 1, Max = 1 };
    public RandomRange ProcessedPitchSemitones { get; set; } = new() { Min = 0, Max = 0 };
}

public sealed class EffectChainSettings
{
    public double Volume { get; set; } = 1;
    public double Pan { get; set; }
    public double SpeedPitch { get; set; } = 1;
    public double ProcessedPitchSemitones { get; set; }
    public bool LockPitch { get; set; }
    public FilterSettings Filter { get; set; } = new();
    public DistortionSettings Distortion { get; set; } = new();
    public RingModSettings RingMod { get; set; } = new();
    public ReverbSettings Reverb { get; set; } = new();
    public EffectRandomization Randomization { get; set; } = new();
}

public sealed class MidiAssignment
{
    public string? InputDevice { get; set; }
    public int MidiChannel { get; set; } = -1;
    public int? NoteNumber { get; set; }
}

public sealed class MidiCcRule
{
    public string InputDevice { get; set; } = "Any";
    public int MidiChannel { get; set; } = -1;
    public int CcNumber { get; set; }
    public string TargetType { get; set; } = "selected-keys";
    public List<int> TargetKeys { get; set; } = [];
    public string TargetParameter { get; set; } = "volume";
    public string BehaviorMode { get; set; } = "direct";
}

public sealed class PlaylistItem
{
    public int TargetKeyCode { get; set; }
    public double DelayMs { get; set; }
}

public sealed class PlaylistDefinition
{
    public QueueMode QueueMode { get; set; } = QueueMode.Sequential;
    public PlaylistAdvanceMode AdvanceMode { get; set; } = PlaylistAdvanceMode.Auto;
    public bool Loop { get; set; }
    public bool Shuffle { get; set; }
    public List<PlaylistItem> Items { get; set; } = [];
}

public sealed class KeyBindingConfig
{
    public int KeyCode { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#323b47";
    public string? SoundRef { get; set; }
    public PlaylistDefinition? Playlist { get; set; }
    public KeyMode KeyMode { get; set; } = KeyMode.Sustain;
    public KeyMode ShiftKeyMode { get; set; } = KeyMode.Sustain;
    public FadeSettings Fade { get; set; } = new();
    public bool Loop { get; set; }
    public ChannelPriority Priority { get; set; } = ChannelPriority.Normal;
    public int? AutoKillGroup { get; set; }
    public bool LimitOnePlay { get; set; }
    public OffsetSettings Offsets { get; set; } = new();
    public EffectChainSettings Effects { get; set; } = new();
    public MidiAssignment Midi { get; set; } = new();
}

public sealed class MasterDynamicsSettings
{
    public bool Enabled { get; set; } = true;
    public double ThresholdDb { get; set; } = -4;
    public double Ratio { get; set; } = 4;
}

public sealed class BackgroundInputSettings
{
    public bool Enabled { get; set; }
    public bool RequireModifierCombo { get; set; }
    public bool ForegroundOnTrigger { get; set; }
    public bool OnlyPlaylists { get; set; }
}

public sealed class AudioSettings
{
    public int SampleRate { get; set; } = 48000;
    public int LatencyMs { get; set; } = 8;
    public int OutputDeviceIndex { get; set; } = -1;
    public int InputDeviceIndex { get; set; } = -1;
    public string ChannelPair { get; set; } = "1/2";
}

public sealed class PreferencesSettings
{
    public string Theme { get; set; } = "system";
    public int UiRefreshRate { get; set; } = 30;
    public string ChannelMeterSize { get; set; } = "normal";
    public DetailViewMode DefaultViewMode { get; set; } = DetailViewMode.Detailed;
    public bool AnimatedKeyGlow { get; set; } = true;
    public bool InfiniteUndo { get; set; } = true;
}

public sealed class GlobalSettings
{
    public AudioSettings Audio { get; set; } = new();
    public BackgroundInputSettings BackgroundInput { get; set; } = new();
    public PreferencesSettings Preferences { get; set; } = new();
    public MasterDynamicsSettings MasterDynamics { get; set; } = new();
    public double MasterVolume { get; set; } = 1;
    public bool SaveMidiInKeymap { get; set; } = true;
    public List<MidiCcRule> MidiCcRules { get; set; } = [];
}

public sealed class KeymapDocument
{
    public string Version { get; set; } = "1.0.0";
    public List<KeyBindingConfig> Keys { get; set; } = [];
    public GlobalSettings GlobalSettings { get; set; } = new();
}

public sealed class AudioAsset
{
    public required string FilePath { get; init; }
    public required string Name { get; init; }
    public required int SampleHandle { get; init; }
    public required int SampleRate { get; init; }
    public required double DurationSec { get; init; }
}

public sealed class PlaybackInstance
{
    public required Guid Id { get; init; }
    public required int KeyCode { get; init; }
    public required int ChannelHandle { get; init; }
    public required string SoundName { get; init; }
    public required DateTime StartedAtUtc { get; init; }
    public bool IsPaused { get; set; }
    public bool IsLooping { get; set; }
    public bool IsMuted { get; set; }
    public double DurationSec { get; set; }
}

public sealed class RecentKeymapEntry
{
    public required string Path { get; init; }
    public required DateTime LastOpenedUtc { get; init; }
}
