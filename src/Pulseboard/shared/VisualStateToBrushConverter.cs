using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Pulseboard.shared;

public sealed class VisualStateToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            PlaybackVisualState.Empty => Brush.Parse("#1f2630"),
            PlaybackVisualState.Assigned => Brush.Parse("#2d4668"),
            PlaybackVisualState.Playing => Brush.Parse("#2a9d8f"),
            PlaybackVisualState.Looping => Brush.Parse("#f4a261"),
            PlaybackVisualState.Paused => Brush.Parse("#8d99ae"),
            PlaybackVisualState.MidiAssigned => Brush.Parse("#5d5fef"),
            PlaybackVisualState.Playlist => Brush.Parse("#d45d79"),
            PlaybackVisualState.Spent => Brush.Parse("#5c2e2e"),
            _ => Brush.Parse("#1f2630")
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
