namespace Pulseboard.state;

public sealed class PlaybackChannelViewModel : BindableBase
{
    private string _keyLabel = string.Empty;
    private string _soundName = string.Empty;
    private double _progress;
    private string _elapsed = "00:00.00";
    private string _remaining = "-00:00.00";
    private bool _showRemaining;
    private bool _isLooping;
    private bool _isPaused;
    private bool _isFading;

    public Guid Id { get; init; }

    public int KeyCode { get; init; }

    public string KeyLabel
    {
        get => _keyLabel;
        set => SetProperty(ref _keyLabel, value);
    }

    public string SoundName
    {
        get => _soundName;
        set => SetProperty(ref _soundName, value);
    }

    public double Progress
    {
        get => _progress;
        set => SetProperty(ref _progress, value);
    }

    public string Elapsed
    {
        get => _elapsed;
        set => SetProperty(ref _elapsed, value);
    }

    public string Remaining
    {
        get => _remaining;
        set => SetProperty(ref _remaining, value);
    }

    public bool ShowRemaining
    {
        get => _showRemaining;
        set => SetProperty(ref _showRemaining, value);
    }

    public string TimeLabel => ShowRemaining ? Remaining : Elapsed;

    public bool IsLooping
    {
        get => _isLooping;
        set => SetProperty(ref _isLooping, value);
    }

    public bool IsPaused
    {
        get => _isPaused;
        set => SetProperty(ref _isPaused, value);
    }

    public bool IsFading
    {
        get => _isFading;
        set => SetProperty(ref _isFading, value);
    }

    public void NotifyTimeLabelChanged() => Raise(nameof(TimeLabel));
}
