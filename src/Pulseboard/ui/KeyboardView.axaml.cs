using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Pulseboard.state;

namespace Pulseboard.ui;

public partial class KeyboardView : UserControl
{
    private Point _dragOrigin;
    private KeyBindingViewModel? _dragSource;

    public KeyboardView()
    {
        InitializeComponent();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void OnKeyPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control || control.DataContext is not KeyBindingViewModel key || Vm is null)
        {
            return;
        }

        _dragOrigin = e.GetPosition(this);
        _dragSource = key;
        var modifiers = e.KeyModifiers;
        if (modifiers.HasFlag(KeyModifiers.Control) || modifiers.HasFlag(KeyModifiers.Meta))
        {
            Vm.ToggleSelection(key);
        }
        else if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            Vm.RangeSelect(key);
        }
        else
        {
            Vm.SelectSingle(key);
        }
    }

    private async void OnKeyPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragSource is null || sender is not Control control)
        {
            return;
        }

        if (!e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var dist = e.GetPosition(this) - _dragOrigin;
        if (Math.Abs(dist.X) < 6 && Math.Abs(dist.Y) < 6)
        {
            return;
        }

        var data = new DataObject();
        data.Set("pulseboard/keycode", _dragSource.KeyCode.ToString());
        await DragDrop.DoDragDrop(e, data, DragDropEffects.Move | DragDropEffects.Copy);
        _dragSource = null;
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains(DataFormats.Files) || e.Data.Contains("pulseboard/keycode")
            ? DragDropEffects.Copy | DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (sender is not Control control || control.DataContext is not KeyBindingViewModel target || Vm is null)
        {
            return;
        }

        if (e.Data.Contains("pulseboard/keycode"))
        {
            var payload = e.Data.Get("pulseboard/keycode")?.ToString();
            if (int.TryParse(payload, out var sourceCode))
            {
                var copy = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
                Vm.MoveOrCopyAssignment(sourceCode, target.KeyCode, copy);
            }

            return;
        }

        var files = ExtractDroppedFilePaths(e.Data);
        if (files.Count == 0)
        {
            return;
        }

        if (files.Count == 1)
        {
            await Vm.AssignSoundAsync(target.KeyCode, files[0]);
            return;
        }

        await Vm.AssignSequentialAsync(target.KeyCode, files);
    }

    private static List<string> ExtractDroppedFilePaths(IDataObject data)
    {
        var paths = new List<string>();
        if (data.Contains(DataFormats.Files))
        {
            var raw = data.Get(DataFormats.Files);
            if (raw is IEnumerable<IStorageItem> storageItems)
            {
                foreach (var file in storageItems)
                {
                    var path = file.TryGetLocalPath();
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        paths.Add(path);
                    }
                }
            }
            else if (raw is IEnumerable<string> rawPaths)
            {
                paths.AddRange(rawPaths.Where(File.Exists));
            }
        }

        if (paths.Count == 0 && data.Contains(DataFormats.Text))
        {
            var text = data.Get(DataFormats.Text)?.ToString();
            if (!string.IsNullOrWhiteSpace(text) && File.Exists(text))
            {
                paths.Add(text);
            }
        }

        return paths;
    }
}
