using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Pulseboard.shared;
using Pulseboard.state;

namespace Pulseboard.app;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly string _appDataRoot;
    private readonly HashSet<Key> _pressedKeys = [];

    public MainWindow()
    {
        InitializeComponent();

        _appDataRoot = ResolveAppDataRoot();
        Directory.CreateDirectory(_appDataRoot);

        _vm = new MainViewModel(_appDataRoot);
        DataContext = _vm;

        Opened += OnOpenedAsync;
        Closed += OnClosedWindow;
        Deactivated += (_, _) => _pressedKeys.Clear();
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnWindowKeyUp, RoutingStrategies.Tunnel);
    }

    private async void OnOpenedAsync(object? sender, EventArgs e)
    {
        await _vm.InitializeAsync();
    }

    private void OnClosedWindow(object? sender, EventArgs e)
    {
        _vm.PersistPreferencesAsync().GetAwaiter().GetResult();
        _vm.Dispose();
    }

    private async void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        var inTextInput = IsTextInputContext(e.Source);
        if (inTextInput)
        {
            // Do not intercept editor typing (e.g. fade fields backspace/delete).
            return;
        }

        if (_pressedKeys.Contains(e.Key))
        {
            return;
        }

        _pressedKeys.Add(e.Key);

        if (HandleGlobalShortcut(e))
        {
            e.Handled = true;
            return;
        }

        if (KeyDefinitions.ByAvaloniaKey.TryGetValue(e.Key, out var def))
        {
            var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            await _vm.TriggerByKeyCodeAsync(def.KeyCode, shift, isKeyDown: true);
            e.Handled = true;
        }
    }

    private void OnWindowKeyUp(object? sender, KeyEventArgs e)
    {
        _pressedKeys.Remove(e.Key);

        if (IsTextInputContext(e.Source))
        {
            return;
        }

        if (KeyDefinitions.ByAvaloniaKey.TryGetValue(e.Key, out var def))
        {
            var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            _ = _vm.TriggerByKeyCodeAsync(def.KeyCode, shift, isKeyDown: false);
            e.Handled = true;
        }
    }

    private bool HandleGlobalShortcut(KeyEventArgs e)
    {
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        if (e.Key == Key.Escape)
        {
            _vm.KillAllCommand.Execute(null);
            _vm.StatusText = "Panic: all kill";
            return true;
        }

        if (e.Key is Key.Delete or Key.Back && !(ctrl && shift))
        {
            _vm.KillLowerPriorityCommand.Execute(null);
            return true;
        }

        if (ctrl && shift && e.Key is Key.Delete or Key.Back)
        {
            _vm.FadeOutAllCommand.Execute(null);
            return true;
        }

        if (ctrl && shift && e.Key == Key.Q)
        {
            _vm.KillQueuesCommand.Execute(null);
            return true;
        }

        if (ctrl && shift && e.Key == Key.R)
        {
            ToggleOutputRecording();
            return true;
        }

        if (ctrl && shift && e.Key == Key.D1)
        {
            _vm.ResetLimitOnePlayCommand.Execute(null);
            return true;
        }

        if (ctrl && shift && e.Key == Key.F12)
        {
            _vm.KillAllCommand.Execute(null);
            _vm.StatusText = "Emergency stop executed";
            return true;
        }

        return false;
    }

    private void OnNewKeymap(object? sender, RoutedEventArgs e)
    {
        _vm.NewKeymap();
    }

    private async void OnOpenKeymap(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Open Keymap",
            FileTypeFilter =
            [
                new FilePickerFileType("Pulseboard Keymap")
                {
                    Patterns = ["*.keymap", "*.json"]
                }
            ]
        });

        var picked = file.FirstOrDefault();
        if (picked is null)
        {
            return;
        }

        var localPath = picked.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(localPath))
        {
            return;
        }

        await _vm.LoadKeymapAsync(localPath);
    }

    private async void OnSaveKeymap(object? sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_vm.CurrentKeymapPath))
        {
            await _vm.SaveKeymapAsync(_vm.CurrentKeymapPath);
            return;
        }

        OnSaveAsKeymap(sender, e);
    }

    private async void OnSaveAsKeymap(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Keymap",
            SuggestedFileName = "session.keymap",
            FileTypeChoices =
            [
                new FilePickerFileType("Pulseboard Keymap")
                {
                    Patterns = ["*.keymap"]
                }
            ]
        });

        if (file is null)
        {
            return;
        }

        var localPath = file.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(localPath))
        {
            return;
        }

        await _vm.SaveKeymapAsync(localPath);
    }

    private async void OnSaveWithSounds(object? sender, RoutedEventArgs e)
    {
        var folder = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Choose Output Folder"
        });

        var picked = folder.FirstOrDefault();
        if (picked is null)
        {
            return;
        }

        var output = picked.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(output))
        {
            return;
        }

        await _vm.SaveWithSoundsAsync(output, $"portable_{DateTime.Now:yyyyMMdd_HHmmss}");
    }

    private async void OnRecentKeymaps(object? sender, RoutedEventArgs e)
    {
        var top = _vm.RecentKeymaps.FirstOrDefault();
        if (top is null || !File.Exists(top.Path))
        {
            await ShowMessageAsync("Recent Keymaps", "No recent keymap is available.");
            return;
        }

        await _vm.LoadKeymapAsync(top.Path);
    }

    private async void OnPreferences(object? sender, RoutedEventArgs e)
    {
        await ShowMessageAsync(
            "Preferences",
            "Audio / Interface / Background Input / MIDI / Misc preferences UI is active as an MVP shell. Detailed preference persistence is wired for iterative expansion.");
    }

    private void OnNewInstance(object? sender, RoutedEventArgs e)
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exe))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = exe,
            Arguments = "--instance",
            UseShellExecute = true
        });
    }

    private async void OnPrintKeymap(object? sender, RoutedEventArgs e)
    {
        var printable = _vm.GeneratePrintableKeymap();
        var dir = Path.Combine(_appDataRoot, "prints");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"keymap_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        await File.WriteAllTextAsync(path, printable);
        _vm.StatusText = $"Keymap exported for print: {path}";
    }

    private async void OnHelp(object? sender, RoutedEventArgs e)
    {
        await ShowMessageAsync(
            "Contextual Help",
            "Tip: drag audio files onto keys, press keys to trigger, use Escape for panic all-kill, and Ctrl/Cmd+Shift+R to toggle output recording.");
    }

    private async void OnAbout(object? sender, RoutedEventArgs e)
    {
        await ShowMessageAsync(
            "About Pulseboard",
            "Pulseboard is a new low-latency sample trigger workstation built for live performance and broadcasting workflows.");
    }

    private void OnToggleOutputRecording(object? sender, RoutedEventArgs e)
    {
        ToggleOutputRecording();
    }

    private void ToggleOutputRecording()
    {
        var dir = Path.Combine(_appDataRoot, "recordings");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"output_{DateTime.Now:yyyyMMdd_HHmmss}.wav");
        _vm.ToggleOutputRecording(path);
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 520,
            Height = 240,
            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    new Button
                    {
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                        Content = "Close",
                        Width = 88
                    }
                }
            }
        };

        if (dialog.Content is StackPanel panel && panel.Children[1] is Button close)
        {
            close.Click += (_, _) => dialog.Close();
        }

        await dialog.ShowDialog(this);
    }

    private bool IsTextInputContext(object? source)
    {
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (IsTextLikeControl(focused))
        {
            return true;
        }

        if (source is Visual visual)
        {
            return visual.GetSelfAndVisualAncestors().Any(IsTextLikeControl);
        }

        return false;
    }

    private static bool IsTextLikeControl(object? control)
    {
        return control is TextBox or NumericUpDown;
    }

    private static string ResolveAppDataRoot()
    {
        if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrWhiteSpace(home))
            {
                return Path.Combine(home, "Library", "Application Support", "Pulseboard");
            }
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Pulseboard");
    }
}
