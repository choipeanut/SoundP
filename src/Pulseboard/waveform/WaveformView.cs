using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Pulseboard.waveform;

public sealed class WaveformView : Control
{
    public static readonly StyledProperty<IReadOnlyList<float>> PeaksProperty =
        AvaloniaProperty.Register<WaveformView, IReadOnlyList<float>>(nameof(Peaks), []);

    public static readonly StyledProperty<double> StartNormalizedProperty =
        AvaloniaProperty.Register<WaveformView, double>(nameof(StartNormalized), 0);

    public static readonly StyledProperty<double> EndNormalizedProperty =
        AvaloniaProperty.Register<WaveformView, double>(nameof(EndNormalized), 1);

    public IReadOnlyList<float> Peaks
    {
        get => GetValue(PeaksProperty);
        set => SetValue(PeaksProperty, value);
    }

    public double StartNormalized
    {
        get => GetValue(StartNormalizedProperty);
        set => SetValue(StartNormalizedProperty, value);
    }

    public double EndNormalized
    {
        get => GetValue(EndNormalizedProperty);
        set => SetValue(EndNormalizedProperty, value);
    }

    public event EventHandler<double>? SeekRequested;

    public WaveformView()
    {
        this.AddHandler(PointerPressedEvent, OnPointerPressed, handledEventsToo: true);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        context.FillRectangle(Brush.Parse("#0f141b"), bounds);

        if (Peaks.Count == 0 || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var centerY = bounds.Height / 2;
        var widthPer = bounds.Width / Peaks.Count;
        var stroke = new Pen(Brush.Parse("#7fd1b9"), 1);
        for (var i = 0; i < Peaks.Count; i++)
        {
            var x = i * widthPer;
            var y = Peaks[i] * (bounds.Height * 0.45);
            context.DrawLine(stroke, new Point(x, centerY - y), new Point(x, centerY + y));
        }

        var startX = bounds.Width * Math.Clamp(StartNormalized, 0, 1);
        var endX = bounds.Width * Math.Clamp(EndNormalized, 0, 1);
        var markerPen = new Pen(Brush.Parse("#ffdd57"), 2);
        context.DrawLine(markerPen, new Point(startX, 0), new Point(startX, bounds.Height));
        context.DrawLine(markerPen, new Point(endX, 0), new Point(endX, bounds.Height));
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var p = e.GetPosition(this);
        if (Bounds.Width <= 0)
        {
            return;
        }

        var normalized = Math.Clamp(p.X / Bounds.Width, 0, 1);
        SeekRequested?.Invoke(this, normalized);
    }
}
