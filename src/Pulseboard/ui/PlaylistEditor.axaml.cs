using Avalonia.Controls;
using Avalonia.Interactivity;
using Pulseboard.shared;
using Pulseboard.state;

namespace Pulseboard.ui;

public partial class PlaylistEditor : UserControl
{
    public PlaylistEditor()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnAddSelected(object? sender, RoutedEventArgs e)
    {
        var vm = Vm;
        var selectedKey = vm?.SelectedKey;
        if (vm is null || selectedKey is null)
        {
            return;
        }

        selectedKey.Model.Playlist ??= new PlaylistDefinition();
        foreach (var key in vm.SelectedKeys.Where(k => k.KeyCode != selectedKey.KeyCode))
        {
            selectedKey.Model.Playlist.Items.Add(new PlaylistItem
            {
                TargetKeyCode = key.KeyCode
            });
        }
    }

    private void OnRemoveLast(object? sender, RoutedEventArgs e)
    {
        var playlist = Vm?.SelectedKey?.Model.Playlist;
        if (playlist is null || playlist.Items.Count == 0)
        {
            return;
        }

        playlist.Items.RemoveAt(playlist.Items.Count - 1);
    }
}
