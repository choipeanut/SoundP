using Avalonia.Controls;
using Avalonia.Interactivity;
using Pulseboard.state;

namespace Pulseboard.ui;

public partial class ChannelsMeterView : UserControl
{
    public ChannelsMeterView()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnToggleTime(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not PlaybackChannelViewModel channel)
        {
            return;
        }

        channel.ShowRemaining = !channel.ShowRemaining;
        channel.NotifyTimeLabelChanged();
    }

    private void OnKill(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not PlaybackChannelViewModel channel || Vm is null)
        {
            return;
        }

        Vm.KillChannel(channel.Id);
    }
}
