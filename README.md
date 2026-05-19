# Pulseboard

Pulseboard is a new desktop sample-trigger/soundboard app for live performance, broadcast and presentation workflows.
It is a functional, brand-new implementation inspired by the class of low-latency key-trigger tools, without reusing any original branding assets.

Full Korean user manual:

- `docs/Pulseboard-?ъ슜?ㅻ챸??md`

## Tech Stack

- .NET 9
- Avalonia UI (cross-platform desktop shell)
- SoundFlow/MiniAudio (cross-platform playback, capture, decoding/encoding)
- RtMidi.Core (Windows/macOS MIDI input)
- JSON `.keymap` persistence

## Project Structure

```text
/assets/samples           # bundled example sounds
/examples                 # sample .keymap
/src/Pulseboard
  /app                    # app bootstrap and main window
  /ui                     # keyboard, channel meter, editor panels
  /audio                  # low-latency mixer + playback engine
  /state                  # app store / view models / commands
  /midi                   # MIDI device and note/CC intake
  /persistence            # keymap, preferences, activity logs
  /waveform               # waveform generation and rendering
  /recording              # input/output recording services
  /shared                 # shared models and key definitions
```

## Build and Run

### Fastest (recommended)

```powershell
.\run.ps1
```

Note: `-SandboxCompat` is only for restricted/sandboxed environments.

or double-click / terminal:

```bat
run.bat
```

macOS/Linux:

```bash
bash ./run.sh
```

### Manual

```powershell
dotnet restore src/Pulseboard/Pulseboard.csproj --configfile NuGet.Config
dotnet build src/Pulseboard/Pulseboard.csproj -c Debug
dotnet run --project src/Pulseboard/Pulseboard.csproj --no-build
```

## Windows Installer (Distribution)

Build installer:

```powershell
.\build-installer.ps1 -Version 0.1.0
```

or:

```bat
build-installer.bat -Version 0.1.0
```

Output:

- `dist/installer/Pulseboard-Setup-0.1.0.exe`

Install behavior:

- Per-user install path: `%LocalAppData%\Programs\Pulseboard`
- Creates Start Menu shortcut and Desktop shortcut
- Registers uninstaller in Windows uninstall registry (current user scope)

## macOS App (MacBook)

Build an Apple Silicon app bundle:

```powershell
.\build-macos.ps1 -Version 0.1.0 -Runtime osx-arm64
```

On macOS:

```bash
bash ./build-macos.sh --version 0.1.0 --runtime osx-arm64
```

Intel Mac build:

```bash
bash ./build-macos.sh --version 0.1.0 --runtime osx-x64
```

Output:

- `dist/macos/Pulseboard-0.1.0-osx-arm64.zip`
- `dist/macos/osx-arm64/Pulseboard.app`

First launch notes:

- The app is unsigned, so macOS Gatekeeper may require right-click > Open or local signing/notarization for public distribution.
- Microphone recording uses the macOS microphone permission prompt.

## Current Feature Coverage

- 88-key onscreen keyboard split into main/navigation/numpad with collapsible sections
- drag-and-drop sound assignment (single and multi-file sequential)
- keyboard trigger playback
- keymap save/load (`.keymap`, UTF-8 JSON), save-with-sounds portable export
- key modes: sustain/restart/kill/kill-hold/fade/fade-hold/mute/mute-hold/pause/pause-hold
- offsets, looping, limit-one-play, priority/autokill/autofade behavior
- channel meter with per-instance kill
- waveform preview and seek-to-position
- playlist key (sequential/simultaneous/step-through)
- MIDI note input trigger and per-key MIDI note assignment
- input recording and Pulseboard output mix recording (WAV)
- multi-instance launch (new app instance)
- activity logging (tab log + JSONL)

## Keymap JSON Example

See: `examples/demo.keymap`.

Minimal skeleton:

```json
{
  "version": "1.0.0",
  "keys": [
    {
      "keyCode": 17,
      "keyName": "Q",
      "label": "Pulse Hit",
      "soundRef": "../assets/samples/pulse_hit.wav",
      "keyMode": "Sustain",
      "shiftKeyMode": "Restart",
      "loop": false
    }
  ],
  "globalSettings": {
    "audio": { "sampleRate": 48000, "latencyMs": 8 },
    "masterVolume": 1.0
  }
}
```

## Testing Guide

1. Launch app, drag files from `assets/samples` onto keys.
2. Press assigned keys (e.g., Q/W/E in `examples/demo.keymap`) and confirm immediate playback.
3. Toggle key mode in Key Detail panel and verify behavior differences.
4. Save keymap, reopen it, and confirm restored assignments/settings.
5. Start output recording, trigger sounds, stop recording, and verify WAV file in the Pulseboard app data `recordings` folder.
6. Press `Escape` for panic all-kill and `Ctrl/Cmd+Shift+1` to reset limit-one-play.

## Known Gaps / Limitations

- Effects chain UI is present, but advanced DSP (true per-key EQ/distortion/ringmod/convolution) is scaffolded and not fully implemented yet.
- Master limiter/compressor is currently UI/MVP hook and needs dedicated DSP stage.
- Background global key input is not yet implemented as system-wide hook.
- MIDI CC rule system is scaffolded in models but mapping behaviors are not fully wired.
- Print currently exports a printable text layout (not native print dialog PDF pipeline).
- macOS distribution is currently unsigned/not notarized.
