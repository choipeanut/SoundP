using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Avalonia.Threading;
using Pulseboard.audio;
using Pulseboard.midi;
using Pulseboard.persistence;
using Pulseboard.recording;
using Pulseboard.shared;
using Pulseboard.waveform;

namespace Pulseboard.state;

public sealed class MainViewModel : BindableBase, IDisposable
{
    private readonly KeymapStore _keymapStore;
    private readonly PreferencesStore _preferencesStore;
    private readonly ActivityLogger _activityLogger;
    private readonly AudioEngine _audioEngine;
    private readonly MidiService _midiService;
    private readonly RecorderService _recorderService;
    private readonly WaveformService _waveformService;
    private readonly LinkedList<string> _recentAudioFolders = [];

    private KeyBindingViewModel? _selectedKey;
    private string? _currentKeymapPath;
    private bool _isMainSectionOpen = true;
    private bool _isNavSectionOpen = true;
    private bool _isNumpadSectionOpen = true;
    private double _masterVolume = 1;
    private bool _outputRecordingEnabled;
    private DetailViewMode _detailViewMode = DetailViewMode.Detailed;
    private string _statusText = "Ready";
    private float _inputLevel;
    private string _searchText = string.Empty;
    private double _waveStartNormalized;
    private double _waveEndNormalized = 1;
    private string _selectedFadeInSeconds = "0.015";
    private string _selectedFadeOutSeconds = "0.045";

    public MainViewModel(string appDataRoot)
    {
        _keymapStore = new KeymapStore();
        _preferencesStore = new PreferencesStore(appDataRoot);
        _activityLogger = new ActivityLogger(appDataRoot);
        _audioEngine = new AudioEngine(_activityLogger);
        _midiService = new MidiService();
        _recorderService = new RecorderService(_audioEngine);
        _waveformService = new WaveformService();

        NewKeymapCommand = new RelayCommand(NewKeymap);
        UndoCommand = new RelayCommand(() => { });
        RedoCommand = new RelayCommand(() => { });
        ResetLimitOnePlayCommand = new RelayCommand(ResetLimitOnePlay);
        KillAllCommand = new RelayCommand(() => _audioEngine.AllKill(includeHighest: true));
        KillLowerPriorityCommand = new RelayCommand(_audioEngine.KillLowerPriority);
        FadeOutAllCommand = new RelayCommand(() => _audioEngine.FadeOutAll(220));
        KillQueuesCommand = new RelayCommand(() => { });

        _audioEngine.PlaybackSnapshot += OnPlaybackSnapshot;
        _recorderService.InputLevel += (_, value) => InputLevel = value;
        _recorderService.OutputRecordingState += (_, enabled) => OutputRecordingEnabled = enabled;
        _midiService.NoteOn += OnMidiNoteOn;
        _midiService.NoteOff += OnMidiNoteOff;

        BuildDefaultKeys();
    }

    public ObservableCollection<KeyBindingViewModel> Keys { get; } = [];
    public ObservableCollection<KeyBindingViewModel> MainKeys { get; } = [];
    public ObservableCollection<KeyBindingViewModel> NavigationKeys { get; } = [];
    public ObservableCollection<KeyBindingViewModel> NumpadKeys { get; } = [];
    public ObservableCollection<KeyBindingViewModel> SelectedKeys { get; } = [];
    public ObservableCollection<PlaybackChannelViewModel> Channels { get; } = [];
    public ObservableCollection<RecentKeymapEntry> RecentKeymaps { get; } = [];

    public RelayCommand NewKeymapCommand { get; }
    public RelayCommand UndoCommand { get; }
    public RelayCommand RedoCommand { get; }
    public RelayCommand ResetLimitOnePlayCommand { get; }
    public RelayCommand KillAllCommand { get; }
    public RelayCommand KillLowerPriorityCommand { get; }
    public RelayCommand FadeOutAllCommand { get; }
    public RelayCommand KillQueuesCommand { get; }

    public IReadOnlyList<KeyMode> KeyModes { get; } = Enum.GetValues<KeyMode>();
    public IReadOnlyList<ChannelPriority> Priorities { get; } = Enum.GetValues<ChannelPriority>();
    public IReadOnlyList<DetailViewMode> DetailModes { get; } = Enum.GetValues<DetailViewMode>();
    public IReadOnlyList<QueueMode> PlaylistModes { get; } = Enum.GetValues<QueueMode>();

    public KeyBindingViewModel? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (SetProperty(ref _selectedKey, value))
            {
                RefreshSelectedFadeText();
            }
        }
    }

    public string? CurrentKeymapPath
    {
        get => _currentKeymapPath;
        set => SetProperty(ref _currentKeymapPath, value);
    }

    public bool IsMainSectionOpen
    {
        get => _isMainSectionOpen;
        set
        {
            if (!value && !IsNavSectionOpen && !IsNumpadSectionOpen)
            {
                return;
            }

            SetProperty(ref _isMainSectionOpen, value);
        }
    }

    public bool IsNavSectionOpen
    {
        get => _isNavSectionOpen;
        set
        {
            if (!value && !IsMainSectionOpen && !IsNumpadSectionOpen)
            {
                return;
            }

            SetProperty(ref _isNavSectionOpen, value);
        }
    }

    public bool IsNumpadSectionOpen
    {
        get => _isNumpadSectionOpen;
        set
        {
            if (!value && !IsMainSectionOpen && !IsNavSectionOpen)
            {
                return;
            }

            SetProperty(ref _isNumpadSectionOpen, value);
        }
    }

    public double MasterVolume
    {
        get => _masterVolume;
        set
        {
            if (SetProperty(ref _masterVolume, value))
            {
                _audioEngine.SetMasterVolume(value);
            }
        }
    }

    public bool OutputRecordingEnabled
    {
        get => _outputRecordingEnabled;
        set => SetProperty(ref _outputRecordingEnabled, value);
    }

    public DetailViewMode DetailViewMode
    {
        get => _detailViewMode;
        set => SetProperty(ref _detailViewMode, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public float InputLevel
    {
        get => _inputLevel;
        set => SetProperty(ref _inputLevel, value);
    }

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public string SelectedFadeInSeconds
    {
        get => _selectedFadeInSeconds;
        set
        {
            if (SetProperty(ref _selectedFadeInSeconds, value))
            {
                ApplyFadeSeconds(value, isFadeIn: true);
            }
        }
    }

    public string SelectedFadeOutSeconds
    {
        get => _selectedFadeOutSeconds;
        set
        {
            if (SetProperty(ref _selectedFadeOutSeconds, value))
            {
                ApplyFadeSeconds(value, isFadeIn: false);
            }
        }
    }

    public double WaveStartNormalized
    {
        get => _waveStartNormalized;
        set => SetProperty(ref _waveStartNormalized, value);
    }

    public double WaveEndNormalized
    {
        get => _waveEndNormalized;
        set => SetProperty(ref _waveEndNormalized, value);
    }

    public async Task InitializeAsync()
    {
        var prefs = await _preferencesStore.LoadAsync();
        MasterVolume = prefs.MasterVolume;
        DetailViewMode = prefs.Preferences.DefaultViewMode;
        var audioReady = _audioEngine.Initialize(prefs.Audio);
        _midiService.Configure(null, prefs.SaveMidiInKeymap ? -1 : -1);
        StatusText = audioReady
            ? "Audio engine initialized"
            : "Audio engine failed to initialize. Check audio device permissions/settings.";
    }

    public async Task PersistPreferencesAsync()
    {
        await _preferencesStore.SaveAsync(new GlobalSettings
        {
            MasterVolume = MasterVolume,
            Preferences = new PreferencesSettings
            {
                DefaultViewMode = DetailViewMode
            }
        });
    }

    public void NewKeymap()
    {
        foreach (var key in Keys)
        {
            key.Model.SoundRef = null;
            key.Model.Playlist = null;
            key.Model.Label = key.KeyName;
            key.Model.ColorHex = "#323b47";
            key.Model.LimitOnePlay = false;
            key.RefreshFromModel();
        }

        _audioEngine.AllKill();
        SelectedKeys.Clear();
        SelectedKey = null;
        CurrentKeymapPath = null;
        RefreshSelectedFadeText();
        WaveformPeaks = [];
        Raise(nameof(WaveformPeaks));
        _ = _activityLogger.WriteAsync("new_keymap", "empty");
    }

    public async Task AssignSoundAsync(int keyCode, string path)
    {
        var vm = Keys.FirstOrDefault(k => k.KeyCode == keyCode);
        if (vm is null)
        {
            return;
        }

        var fullPath = Path.GetFullPath(path);
        TrackAudioFolder(Path.GetDirectoryName(fullPath));
        vm.Model.SoundRef = fullPath;
        vm.Model.Playlist = null;
        vm.Model.Label = Path.GetFileNameWithoutExtension(fullPath);
        vm.RefreshFromModel();
        await _audioEngine.LoadAssetAsync(fullPath);
        StatusText = $"Assigned {Path.GetFileName(fullPath)} -> {vm.KeyName}";
    }

    public async Task AssignSequentialAsync(int startKeyCode, IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        var sorted = Keys.OrderBy(k => k.KeyCode).ToList();
        var startIndex = sorted.FindIndex(k => k.KeyCode == startKeyCode);
        if (startIndex < 0)
        {
            return;
        }

        for (var i = 0; i < paths.Count; i++)
        {
            var idx = startIndex + i;
            if (idx >= sorted.Count)
            {
                break;
            }

            await AssignSoundAsync(sorted[idx].KeyCode, paths[i]);
        }
    }

    public async Task TriggerByKeyCodeAsync(int keyCode, bool shiftPressed, bool isKeyDown, CancellationToken cancellationToken = default)
    {
        var vm = Keys.FirstOrDefault(k => k.KeyCode == keyCode);
        if (vm is null)
        {
            return;
        }

        if (isKeyDown)
        {
            if (vm.Model.Playlist is not null)
            {
                await TriggerPlaylistAsync(vm.Model, shiftPressed, cancellationToken);
                return;
            }

            await _audioEngine.TriggerKeyDownAsync(vm.Model, shiftPressed, cancellationToken);
        }
        else
        {
            _audioEngine.TriggerKeyUp(vm.Model, shiftPressed);
        }
    }

    public void SelectSingle(KeyBindingViewModel key)
    {
        foreach (var k in Keys)
        {
            k.IsSelected = false;
        }

        SelectedKeys.Clear();
        key.IsSelected = true;
        SelectedKeys.Add(key);
        SelectedKey = key;
        LoadWaveformPreview();
    }

    public void ToggleSelection(KeyBindingViewModel key)
    {
        key.IsSelected = !key.IsSelected;
        if (key.IsSelected)
        {
            if (!SelectedKeys.Contains(key))
            {
                SelectedKeys.Add(key);
            }

            SelectedKey = key;
            LoadWaveformPreview();
            return;
        }

        SelectedKeys.Remove(key);
        if (SelectedKey == key)
        {
            SelectedKey = SelectedKeys.LastOrDefault();
        }
    }

    public void RangeSelect(KeyBindingViewModel key)
    {
        if (SelectedKey is null)
        {
            SelectSingle(key);
            return;
        }

        var min = Math.Min(SelectedKey.KeyCode, key.KeyCode);
        var max = Math.Max(SelectedKey.KeyCode, key.KeyCode);
        SelectedKeys.Clear();
        foreach (var k in Keys)
        {
            var inRange = k.KeyCode >= min && k.KeyCode <= max;
            k.IsSelected = inRange;
            if (inRange)
            {
                SelectedKeys.Add(k);
            }
        }

        SelectedKey = key;
        LoadWaveformPreview();
    }

    public void MoveOrCopyAssignment(int sourceKeyCode, int targetKeyCode, bool copy)
    {
        if (sourceKeyCode == targetKeyCode)
        {
            return;
        }

        var src = Keys.FirstOrDefault(k => k.KeyCode == sourceKeyCode);
        var dst = Keys.FirstOrDefault(k => k.KeyCode == targetKeyCode);
        if (src is null || dst is null)
        {
            return;
        }

        dst.Model.SoundRef = src.Model.SoundRef;
        dst.Model.Playlist = src.Model.Playlist;
        dst.Model.Label = src.Model.Label;
        dst.Model.ColorHex = src.Model.ColorHex;
        dst.Model.KeyMode = src.Model.KeyMode;
        dst.Model.ShiftKeyMode = src.Model.ShiftKeyMode;
        dst.RefreshFromModel();

        if (!copy)
        {
            src.Model.SoundRef = null;
            src.Model.Playlist = null;
            src.Model.Label = src.KeyName;
            src.Model.ColorHex = "#323b47";
            src.RefreshFromModel();
        }
    }

    public async Task SaveKeymapAsync(string path)
    {
        var document = BuildDocument();
        await _keymapStore.SaveAsync(path, document);
        CurrentKeymapPath = path;
        AddRecent(path);
        await _activityLogger.WriteAsync("save_keymap", path);
        StatusText = $"Saved keymap: {Path.GetFileName(path)}";
    }

    public async Task LoadKeymapAsync(string path)
    {
        var loaded = await _keymapStore.LoadAsync(path);
        ApplyDocument(loaded, Path.GetDirectoryName(path));
        CurrentKeymapPath = path;
        AddRecent(path);
        await _activityLogger.WriteAsync("open_keymap", path);
        StatusText = $"Loaded keymap: {Path.GetFileName(path)}";
    }

    public async Task<string> SaveWithSoundsAsync(string outputDirectory, string keymapName)
    {
        var doc = BuildDocument();
        var portable = await _keymapStore.SaveWithSoundsAsync(outputDirectory, keymapName, doc);
        StatusText = $"Portable set saved: {portable}";
        return portable;
    }

    public void ToggleOutputRecording(string outputPath)
    {
        _recorderService.ToggleOutputRecording(outputPath);
        _ = _activityLogger.WriteAsync(_recorderService.IsOutputRecording ? "recording_start" : "recording_stop", outputPath);
    }

    public void StartInputRecording(string outputPath, int inputDeviceIndex, bool stereo)
    {
        _recorderService.StartInputRecording(outputPath, inputDeviceIndex, stereo ? 2 : 1);
        StatusText = "Input recording started";
    }

    public void StopInputRecording()
    {
        _recorderService.StopInputRecording();
        StatusText = "Input recording stopped";
    }

    public string GeneratePrintableKeymap()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Pulseboard Keymap");
        sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        foreach (var key in Keys.OrderBy(k => k.KeyCode))
        {
            var sound = string.IsNullOrWhiteSpace(key.Model.SoundRef) ? "(empty)" : Path.GetFileName(key.Model.SoundRef);
            sb.AppendLine($"{key.KeyCode:00}\t{key.KeyName}\t{key.Label}\t{sound}");
        }

        return sb.ToString();
    }

    public float[] WaveformPeaks { get; private set; } = [];

    public string[] SupportedAudioExtensions { get; } =
    [
        ".wav", ".aiff", ".aif", ".mp3", ".flac", ".m4a", ".aac", ".ogg", ".alac", ".wma", ".ape",
        ".mp4", ".mov", ".avi"
    ];

    public void Dispose()
    {
        _midiService.Dispose();
        _recorderService.Dispose();
        _audioEngine.Dispose();
    }

    private void BuildDefaultKeys()
    {
        Keys.Clear();
        MainKeys.Clear();
        NavigationKeys.Clear();
        NumpadKeys.Clear();

        foreach (var def in KeyDefinitions.All)
        {
            var model = new KeyBindingConfig
            {
                KeyCode = def.KeyCode,
                KeyName = def.DisplayName,
                Label = def.DisplayName
            };
            var vm = new KeyBindingViewModel(model);
            Keys.Add(vm);
            switch (def.Section)
            {
                case "Main":
                    MainKeys.Add(vm);
                    break;
                case "Navigation":
                    NavigationKeys.Add(vm);
                    break;
                case "Numpad":
                    NumpadKeys.Add(vm);
                    break;
            }
        }
    }

    private KeymapDocument BuildDocument()
    {
        return new KeymapDocument
        {
            Version = "1.0.0",
            Keys = Keys.Select(k => k.Model).ToList(),
            GlobalSettings = new GlobalSettings
            {
                MasterVolume = MasterVolume,
                Preferences = new PreferencesSettings
                {
                    DefaultViewMode = DetailViewMode
                }
            }
        };
    }

    private void ApplyDocument(KeymapDocument document, string? baseDirectory)
    {
        var byKeyCode = document.Keys.ToDictionary(k => k.KeyCode);
        foreach (var key in Keys)
        {
            if (!byKeyCode.TryGetValue(key.KeyCode, out var src))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(src.SoundRef))
            {
                src.SoundRef = NormalizeStoredPath(src.SoundRef);
            }

            if (!string.IsNullOrWhiteSpace(src.SoundRef) && baseDirectory is not null && !Path.IsPathRooted(src.SoundRef))
            {
                src.SoundRef = Path.GetFullPath(Path.Combine(baseDirectory, src.SoundRef));
            }

            if (!string.IsNullOrWhiteSpace(src.SoundRef) && !File.Exists(src.SoundRef))
            {
                src.SoundRef = TryRelink(src.SoundRef, baseDirectory);
            }

            key.Model.Label = src.Label;
            key.Model.ColorHex = src.ColorHex;
            key.Model.SoundRef = src.SoundRef;
            key.Model.Playlist = src.Playlist;
            key.Model.KeyMode = src.KeyMode;
            key.Model.ShiftKeyMode = src.ShiftKeyMode;
            key.Model.Fade = src.Fade;
            key.Model.Offsets = src.Offsets;
            key.Model.Loop = src.Loop;
            key.Model.Priority = src.Priority;
            key.Model.AutoKillGroup = src.AutoKillGroup;
            key.Model.LimitOnePlay = src.LimitOnePlay;
            key.Model.Effects = src.Effects;
            key.Model.Midi = src.Midi;
            key.RefreshFromModel();

            if (!string.IsNullOrWhiteSpace(key.Model.SoundRef) && File.Exists(key.Model.SoundRef))
            {
                TrackAudioFolder(Path.GetDirectoryName(key.Model.SoundRef));
            }
        }

        MasterVolume = document.GlobalSettings.MasterVolume;
        DetailViewMode = document.GlobalSettings.Preferences.DefaultViewMode;
        RefreshSelectedFadeText();
    }

    private void AddRecent(string path)
    {
        var existing = RecentKeymaps.FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            RecentKeymaps.Remove(existing);
        }

        RecentKeymaps.Insert(0, new RecentKeymapEntry
        {
            Path = path,
            LastOpenedUtc = DateTime.UtcNow
        });

        while (RecentKeymaps.Count > 10)
        {
            RecentKeymaps.RemoveAt(RecentKeymaps.Count - 1);
        }
    }

    private void OnPlaybackSnapshot(object? sender, IReadOnlyList<PlaybackInstance> snapshot)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var byId = Channels.ToDictionary(c => c.Id);
            foreach (var playback in snapshot)
            {
                if (!byId.TryGetValue(playback.Id, out var channel))
                {
                    var key = Keys.FirstOrDefault(k => k.KeyCode == playback.KeyCode);
                    channel = new PlaybackChannelViewModel
                    {
                        Id = playback.Id,
                        KeyCode = playback.KeyCode,
                        KeyLabel = key?.Label ?? playback.KeyCode.ToString(),
                        SoundName = playback.SoundName
                    };
                    Channels.Add(channel);
                }

                var elapsed = DateTime.UtcNow - playback.StartedAtUtc;
                channel.Elapsed = FormatTime(elapsed);
                var remainingSec = Math.Max(0, playback.DurationSec - elapsed.TotalSeconds);
                channel.Remaining = "-" + FormatTime(TimeSpan.FromSeconds(remainingSec));
                channel.Progress = playback.DurationSec <= 0 ? 0 : Math.Clamp(elapsed.TotalSeconds / playback.DurationSec, 0, 1);
                channel.IsLooping = playback.IsLooping;
                channel.IsPaused = playback.IsPaused;
                channel.NotifyTimeLabelChanged();
            }

            var activeIds = snapshot.Select(s => s.Id).ToHashSet();
            foreach (var stale in Channels.Where(c => !activeIds.Contains(c.Id)).ToList())
            {
                Channels.Remove(stale);
            }

            var playingKeys = snapshot.Select(x => x.KeyCode).ToHashSet();
            foreach (var key in Keys)
            {
                if (!key.HasAssignment)
                {
                    key.VisualState = PlaybackVisualState.Empty;
                    continue;
                }

                if (key.Model.Playlist is not null)
                {
                    key.VisualState = PlaybackVisualState.Playlist;
                    continue;
                }

                if (key.Model.LimitOnePlay && _audioEngine.ConsumedLimitOnePlayKeys.Contains(key.KeyCode))
                {
                    key.VisualState = PlaybackVisualState.Spent;
                    continue;
                }

                key.VisualState = playingKeys.Contains(key.KeyCode)
                    ? (key.Model.Loop ? PlaybackVisualState.Looping : PlaybackVisualState.Playing)
                    : PlaybackVisualState.Assigned;
            }
        });
    }

    private async Task TriggerPlaylistAsync(KeyBindingConfig playlistKey, bool shiftPressed, CancellationToken cancellationToken)
    {
        var list = playlistKey.Playlist;
        if (list is null || list.Items.Count == 0)
        {
            return;
        }

        if (list.QueueMode == QueueMode.Simultaneous)
        {
            foreach (var item in list.Items)
            {
                await TriggerByKeyCodeAsync(item.TargetKeyCode, shiftPressed, true, cancellationToken);
            }

            return;
        }

        if (list.QueueMode == QueueMode.Sequential)
        {
            foreach (var item in list.Items)
            {
                await TriggerByKeyCodeAsync(item.TargetKeyCode, shiftPressed, true, cancellationToken);
                if (item.DelayMs > 0)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(item.DelayMs), cancellationToken);
                }
            }

            return;
        }

        // Step-through mode: one item per key press.
        var stateKey = $"playlist_step_{playlistKey.KeyCode}";
        if (!_playlistStep.TryGetValue(stateKey, out var index))
        {
            index = 0;
        }

        var next = list.Items[index % list.Items.Count];
        await TriggerByKeyCodeAsync(next.TargetKeyCode, shiftPressed, true, cancellationToken);
        _playlistStep[stateKey] = (index + 1) % list.Items.Count;
    }

    private readonly Dictionary<string, int> _playlistStep = [];

    private static string FormatTime(TimeSpan ts)
    {
        return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}.{ts.Milliseconds / 10:00}";
    }

    private void LoadWaveformPreview()
    {
        if (SelectedKey?.Model.SoundRef is null || !File.Exists(SelectedKey.Model.SoundRef))
        {
            WaveformPeaks = [];
            Raise(nameof(WaveformPeaks));
            WaveStartNormalized = 0;
            WaveEndNormalized = 1;
            return;
        }

        WaveformPeaks = _waveformService.BuildPeaks(SelectedKey.Model.SoundRef);
        WaveStartNormalized = 0;
        WaveEndNormalized = 1;
        Raise(nameof(WaveformPeaks));
    }

    private void OnMidiNoteOn(object? sender, MidiNoteEventArgs e)
    {
        foreach (var key in Keys)
        {
            var midi = key.Model.Midi;
            if (midi.NoteNumber == e.NoteNumber && (midi.MidiChannel <= 0 || midi.MidiChannel == e.Channel))
            {
                _ = TriggerByKeyCodeAsync(key.KeyCode, shiftPressed: false, isKeyDown: true);
            }
        }
    }

    private void OnMidiNoteOff(object? sender, MidiNoteEventArgs e)
    {
        foreach (var key in Keys)
        {
            var midi = key.Model.Midi;
            if (midi.NoteNumber == e.NoteNumber && (midi.MidiChannel <= 0 || midi.MidiChannel == e.Channel))
            {
                _ = TriggerByKeyCodeAsync(key.KeyCode, shiftPressed: false, isKeyDown: false);
            }
        }
    }

    public void AssignMidiToSelected(int noteNumber, int channel, string device)
    {
        foreach (var key in SelectedKeys)
        {
            key.Model.Midi.NoteNumber = noteNumber;
            key.Model.Midi.MidiChannel = channel;
            key.Model.Midi.InputDevice = device;
            key.VisualState = PlaybackVisualState.MidiAssigned;
        }
    }

    public void ApplyVolumeToSelection(double volume)
    {
        foreach (var key in SelectedKeys)
        {
            key.Model.Effects.Volume = volume;
        }
    }

    public void ApplyPanToSelection(double pan)
    {
        foreach (var key in SelectedKeys)
        {
            key.Model.Effects.Pan = pan;
        }
    }

    private void ResetLimitOnePlay()
    {
        _audioEngine.ResetLimitOnePlay();
        StatusText = "Limit 1 play reset";
    }

    public void KillChannel(Guid playbackId)
    {
        _audioEngine.KillPlayback(playbackId);
    }

    public void SeekSelectedPlayback(double normalized)
    {
        if (Channels.Count == 0)
        {
            return;
        }

        _audioEngine.Seek(Channels[0].Id, normalized);
    }

    private void TrackAudioFolder(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return;
        }

        var existing = _recentAudioFolders.FirstOrDefault(x => string.Equals(x, folder, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            _recentAudioFolders.Remove(existing);
        }

        _recentAudioFolders.AddFirst(folder);
        while (_recentAudioFolders.Count > 10)
        {
            _recentAudioFolders.RemoveLast();
        }
    }

    private string? TryRelink(string missingPath, string? baseDirectory)
    {
        if (File.Exists(missingPath))
        {
            return missingPath;
        }

        var fileName = Path.GetFileName(missingPath);
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(baseDirectory))
        {
            candidates.Add(baseDirectory);
            candidates.Add(Path.Combine(baseDirectory, "sounds"));
            candidates.Add(Path.Combine(baseDirectory, "assets", "samples"));
        }

        candidates.AddRange(_recentAudioFolders);
        foreach (var folder in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            var found = Directory.EnumerateFiles(folder, fileName, SearchOption.AllDirectories).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(found))
            {
                return found;
            }
        }

        return null;
    }

    private static string NormalizeStoredPath(string path)
    {
        return OperatingSystem.IsWindows()
            ? path
            : path.Replace('\\', Path.DirectorySeparatorChar);
    }

    private void RefreshSelectedFadeText()
    {
        if (SelectedKey is null)
        {
            _selectedFadeInSeconds = "0.015";
            _selectedFadeOutSeconds = "0.045";
            Raise(nameof(SelectedFadeInSeconds));
            Raise(nameof(SelectedFadeOutSeconds));
            return;
        }

        _selectedFadeInSeconds = FormatSeconds(SelectedKey.Model.Fade.FadeInMs);
        _selectedFadeOutSeconds = FormatSeconds(SelectedKey.Model.Fade.FadeOutMs);
        Raise(nameof(SelectedFadeInSeconds));
        Raise(nameof(SelectedFadeOutSeconds));
    }

    private void ApplyFadeSeconds(string text, bool isFadeIn)
    {
        if (SelectedKey is null)
        {
            return;
        }

        if (!TryParseSeconds(text, out var seconds))
        {
            return;
        }

        var ms = Math.Max(0, seconds * 1000.0);
        if (isFadeIn)
        {
            SelectedKey.Model.Fade.FadeInMs = ms;
        }
        else
        {
            SelectedKey.Model.Fade.FadeOutMs = ms;
        }
    }

    public void CommitFadeInputs()
    {
        if (SelectedKey is null)
        {
            return;
        }

        ApplyFadeSeconds(SelectedFadeInSeconds, isFadeIn: true);
        ApplyFadeSeconds(SelectedFadeOutSeconds, isFadeIn: false);
        RefreshSelectedFadeText();
    }

    private static bool TryParseSeconds(string text, out double seconds)
    {
        var raw = text.Trim();
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.CurrentCulture, out seconds))
        {
            return true;
        }

        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds))
        {
            return true;
        }

        var swapped = raw.Contains(',')
            ? raw.Replace(',', '.')
            : raw.Replace('.', ',');
        return double.TryParse(swapped, NumberStyles.Float, CultureInfo.CurrentCulture, out seconds);
    }

    private static string FormatSeconds(double ms)
    {
        return (ms / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
    }
}
