using RtMidi.Core;
using RtMidi.Core.Devices;
using RtMidi.Core.Messages;

namespace Pulseboard.midi;

public sealed class MidiService : IDisposable
{
    private readonly List<IMidiInputDevice> _opened = [];
    private readonly object _gate = new();
    private string? _selectedDeviceName;
    private int _channelFilter = -1;

    public event EventHandler<MidiNoteEventArgs>? NoteOn;
    public event EventHandler<MidiNoteEventArgs>? NoteOff;
    public event EventHandler<MidiCcEventArgs>? Cc;

    public IReadOnlyList<string> ListInputDevices()
    {
        try
        {
            return MidiDeviceManager.Default.InputDevices.Select(device => device.Name).ToList();
        }
        catch
        {
            return [];
        }
    }

    public void Configure(string? selectedDeviceName, int channelFilter)
    {
        lock (_gate)
        {
            _selectedDeviceName = selectedDeviceName;
            _channelFilter = channelFilter;
            CloseAll();

            IReadOnlyList<RtMidi.Core.Devices.Infos.IMidiInputDeviceInfo> devices;
            try
            {
                devices = MidiDeviceManager.Default.InputDevices.ToList();
            }
            catch
            {
                return;
            }

            foreach (var info in devices)
            {
                if (!string.IsNullOrWhiteSpace(selectedDeviceName) &&
                    !string.Equals(selectedDeviceName, info.Name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                try
                {
                    var midiIn = info.CreateDevice();
                    midiIn.NoteOn += OnMidiNoteOn;
                    midiIn.NoteOff += OnMidiNoteOff;
                    midiIn.ControlChange += OnMidiControlChange;
                    if (midiIn.Open())
                    {
                        _opened.Add(midiIn);
                    }
                    else
                    {
                        midiIn.Dispose();
                    }
                }
                catch
                {
                    // Keep the app usable if one MIDI device or native backend fails.
                }
            }
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            CloseAll();
        }
    }

    private void OnMidiNoteOn(IMidiInputDevice sender, in NoteOnMessage message)
    {
        var channel = (int)message.Channel + 1;
        if (_channelFilter > 0 && _channelFilter != channel)
        {
            return;
        }

        if (message.Velocity <= 0)
        {
            NoteOff?.Invoke(this, new MidiNoteEventArgs
            {
                Device = sender.Name,
                Channel = channel,
                NoteNumber = (int)message.Key,
                Velocity = 0
            });
            return;
        }

        NoteOn?.Invoke(this, new MidiNoteEventArgs
        {
            Device = sender.Name,
            Channel = channel,
            NoteNumber = (int)message.Key,
            Velocity = message.Velocity
        });
    }

    private void OnMidiNoteOff(IMidiInputDevice sender, in NoteOffMessage message)
    {
        var channel = (int)message.Channel + 1;
        if (_channelFilter > 0 && _channelFilter != channel)
        {
            return;
        }

        NoteOff?.Invoke(this, new MidiNoteEventArgs
        {
            Device = sender.Name,
            Channel = channel,
            NoteNumber = (int)message.Key,
            Velocity = message.Velocity
        });
    }

    private void OnMidiControlChange(IMidiInputDevice sender, in ControlChangeMessage message)
    {
        var channel = (int)message.Channel + 1;
        if (_channelFilter > 0 && _channelFilter != channel)
        {
            return;
        }

        Cc?.Invoke(this, new MidiCcEventArgs
        {
            Device = sender.Name,
            Channel = channel,
            CcNumber = message.Control,
            Value = message.Value
        });
    }

    private void CloseAll()
    {
        foreach (var midiIn in _opened)
        {
            midiIn.NoteOn -= OnMidiNoteOn;
            midiIn.NoteOff -= OnMidiNoteOff;
            midiIn.ControlChange -= OnMidiControlChange;
            midiIn.Close();
            midiIn.Dispose();
        }

        _opened.Clear();
    }
}

public sealed class MidiNoteEventArgs : EventArgs
{
    public required string Device { get; init; }
    public required int Channel { get; init; }
    public required int NoteNumber { get; init; }
    public required int Velocity { get; init; }
}

public sealed class MidiCcEventArgs : EventArgs
{
    public required string Device { get; init; }
    public required int Channel { get; init; }
    public required int CcNumber { get; init; }
    public required int Value { get; init; }
}
