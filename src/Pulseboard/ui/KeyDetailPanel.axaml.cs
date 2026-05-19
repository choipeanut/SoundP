using Avalonia.Controls;
using Avalonia.Input;
using Pulseboard.state;
using Pulseboard.waveform;

namespace Pulseboard.ui;

public partial class KeyDetailPanel : UserControl
{
    public KeyDetailPanel()
    {
        InitializeComponent();
        var waveform = this.FindControl<WaveformView>("WaveformPreview");
        if (waveform is not null)
        {
            waveform.SeekRequested += OnSeekRequested;
        }
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnSeekRequested(object? sender, double normalized)
    {
        Vm?.SeekSelectedPlayback(normalized);
    }

    private void OnFadeFieldKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Vm is null)
        {
            return;
        }

        Vm.CommitFadeInputs();
        TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
        e.Handled = true;
    }
}
