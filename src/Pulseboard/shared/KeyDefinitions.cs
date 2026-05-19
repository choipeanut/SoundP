using Avalonia.Input;

namespace Pulseboard.shared;

public sealed class KeyDefinition
{
    public required int KeyCode { get; init; }
    public required string DisplayName { get; init; }
    public required string Section { get; init; }
    public required Key AvaloniaKey { get; init; }
}

public static class KeyDefinitions
{
    public static readonly IReadOnlyList<KeyDefinition> All = Build();

    public static Dictionary<Key, KeyDefinition> ByAvaloniaKey { get; } =
        All.GroupBy(k => k.AvaloniaKey).ToDictionary(g => g.Key, g => g.First());

    private static List<KeyDefinition> Build()
    {
        var list = new List<KeyDefinition>(88);
        var code = 1;

        void Add(string name, string section, Key key)
        {
            list.Add(new KeyDefinition
            {
                KeyCode = code++,
                DisplayName = name,
                Section = section,
                AvaloniaKey = key
            });
        }

        Add("Esc", "Main", Key.Escape);
        Add("`", "Main", Key.Oem3);
        Add("1", "Main", Key.D1);
        Add("2", "Main", Key.D2);
        Add("3", "Main", Key.D3);
        Add("4", "Main", Key.D4);
        Add("5", "Main", Key.D5);
        Add("6", "Main", Key.D6);
        Add("7", "Main", Key.D7);
        Add("8", "Main", Key.D8);
        Add("9", "Main", Key.D9);
        Add("0", "Main", Key.D0);
        Add("-", "Main", Key.OemMinus);
        Add("=", "Main", Key.OemPlus);
        Add("Back", "Main", Key.Back);
        Add("Tab", "Main", Key.Tab);
        Add("Q", "Main", Key.Q);
        Add("W", "Main", Key.W);
        Add("E", "Main", Key.E);
        Add("R", "Main", Key.R);
        Add("T", "Main", Key.T);
        Add("Y", "Main", Key.Y);
        Add("U", "Main", Key.U);
        Add("I", "Main", Key.I);
        Add("O", "Main", Key.O);
        Add("P", "Main", Key.P);
        Add("[", "Main", Key.OemOpenBrackets);
        Add("]", "Main", Key.OemCloseBrackets);
        Add("\\", "Main", Key.OemPipe);
        Add("Caps", "Main", Key.CapsLock);
        Add("A", "Main", Key.A);
        Add("S", "Main", Key.S);
        Add("D", "Main", Key.D);
        Add("F", "Main", Key.F);
        Add("G", "Main", Key.G);
        Add("H", "Main", Key.H);
        Add("J", "Main", Key.J);
        Add("K", "Main", Key.K);
        Add("L", "Main", Key.L);
        Add(";", "Main", Key.OemSemicolon);
        Add("'", "Main", Key.OemQuotes);
        Add("Enter", "Main", Key.Enter);
        Add("LShift", "Main", Key.LeftShift);
        Add("Z", "Main", Key.Z);
        Add("X", "Main", Key.X);
        Add("C", "Main", Key.C);
        Add("V", "Main", Key.V);
        Add("B", "Main", Key.B);
        Add("N", "Main", Key.N);
        Add("M", "Main", Key.M);
        Add(",", "Main", Key.OemComma);
        Add(".", "Main", Key.OemPeriod);
        Add("/", "Main", Key.OemQuestion);
        Add("RShift", "Main", Key.RightShift);
        Add("LCtrl", "Main", Key.LeftCtrl);
        Add("LAlt", "Main", Key.LeftAlt);
        Add("Space", "Main", Key.Space);
        Add("RCtrl", "Main", Key.RightCtrl);

        Add("Print", "Navigation", Key.PrintScreen);
        Add("Scroll", "Navigation", Key.Scroll);
        Add("Pause", "Navigation", Key.Pause);
        Add("Insert", "Navigation", Key.Insert);
        Add("Home", "Navigation", Key.Home);
        Add("PgUp", "Navigation", Key.PageUp);
        Add("Delete", "Navigation", Key.Delete);
        Add("End", "Navigation", Key.End);
        Add("PgDn", "Navigation", Key.PageDown);
        Add("Up", "Navigation", Key.Up);
        Add("Left", "Navigation", Key.Left);
        Add("Down", "Navigation", Key.Down);
        Add("Right", "Navigation", Key.Right);

        Add("NumLock", "Numpad", Key.NumLock);
        Add("Numpad /", "Numpad", Key.Divide);
        Add("Numpad *", "Numpad", Key.Multiply);
        Add("Numpad -", "Numpad", Key.Subtract);
        Add("Numpad 7", "Numpad", Key.NumPad7);
        Add("Numpad 8", "Numpad", Key.NumPad8);
        Add("Numpad 9", "Numpad", Key.NumPad9);
        Add("Numpad +", "Numpad", Key.Add);
        Add("Numpad 4", "Numpad", Key.NumPad4);
        Add("Numpad 5", "Numpad", Key.NumPad5);
        Add("Numpad 6", "Numpad", Key.NumPad6);
        Add("Numpad 1", "Numpad", Key.NumPad1);
        Add("Numpad 2", "Numpad", Key.NumPad2);
        Add("Numpad 3", "Numpad", Key.NumPad3);
        Add("Numpad Enter", "Numpad", Key.Enter);
        Add("Numpad 0", "Numpad", Key.NumPad0);
        Add("Numpad .", "Numpad", Key.Decimal);

        if (list.Count != 88)
        {
            throw new InvalidOperationException($"Expected 88 keys but got {list.Count}");
        }

        return list;
    }
}
