using Avalonia.Media;
using Pulseboard.shared;

namespace Pulseboard.state;

public sealed class KeyBindingViewModel : BindableBase
{
    private string _label;
    private string _colorHex;
    private PlaybackVisualState _visualState;
    private bool _isSelected;
    private bool _isConsumed;
    private string? _soundRef;
    private bool _isSectionVisible = true;

    public KeyBindingViewModel(KeyBindingConfig model)
    {
        Model = model;
        _label = string.IsNullOrWhiteSpace(model.Label) ? model.KeyName : model.Label;
        _colorHex = model.ColorHex;
        _visualState = model.SoundRef is null && model.Playlist is null
            ? PlaybackVisualState.Empty
            : PlaybackVisualState.Assigned;
        _soundRef = model.SoundRef;
    }

    public KeyBindingConfig Model { get; }

    public int KeyCode => Model.KeyCode;

    public string KeyName => Model.KeyName;

    public string Label
    {
        get => _label;
        set
        {
            if (SetProperty(ref _label, value))
            {
                Model.Label = value;
            }
        }
    }

    public string ColorHex
    {
        get => _colorHex;
        set
        {
            if (SetProperty(ref _colorHex, value))
            {
                Model.ColorHex = value;
                Raise(nameof(KeyBrush));
            }
        }
    }

    public IBrush KeyBrush => new SolidColorBrush(Color.Parse(ColorHex));

    public string? SoundRef
    {
        get => _soundRef;
        set
        {
            if (SetProperty(ref _soundRef, value))
            {
                Model.SoundRef = value;
            }
        }
    }

    public PlaybackVisualState VisualState
    {
        get => _visualState;
        set => SetProperty(ref _visualState, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool IsConsumed
    {
        get => _isConsumed;
        set => SetProperty(ref _isConsumed, value);
    }

    public bool IsSectionVisible
    {
        get => _isSectionVisible;
        set => SetProperty(ref _isSectionVisible, value);
    }

    public bool HasAssignment => Model.SoundRef is not null || Model.Playlist is not null;

    public void RefreshFromModel()
    {
        Label = string.IsNullOrWhiteSpace(Model.Label) ? Model.KeyName : Model.Label;
        ColorHex = Model.ColorHex;
        SoundRef = Model.SoundRef;
        if (!HasAssignment)
        {
            VisualState = PlaybackVisualState.Empty;
        }
        else if (Model.Playlist is not null)
        {
            VisualState = PlaybackVisualState.Playlist;
        }
        else
        {
            VisualState = PlaybackVisualState.Assigned;
        }
    }
}
