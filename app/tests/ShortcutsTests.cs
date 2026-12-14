using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using LOHome.Platform;
using LOHome.Views;

namespace LOHome.Tests;

public sealed class ShortcutsTests
{
    readonly List<string> calls = [];
    readonly TextBox box = new();
    readonly Window window;

    public ShortcutsTests()
    {
        window = new Window { Content = box };
        _ = new Shortcuts(window, () => { calls.Add("search"); box.Focus(); }, () => calls.Add("new"), () => calls.Add("open"));
        window.Show();
        box.Focus();
        Dispatcher.UIThread.RunJobs();
    }

    void Chord(Key key, PhysicalKey physical, RawInputModifiers mods, string? text = null)
    {
        window.KeyPress(key, mods, physical, null);
        if (text != null) window.KeyTextInput(text);   // what the OS sends with the key, if anything
        window.KeyRelease(key, mods, physical, null);
        Dispatcher.UIThread.RunJobs();
    }

    static RawInputModifiers Cmd => Os.Current.UsesCommandKey ? RawInputModifiers.Meta : RawInputModifiers.Control;

    [AvaloniaFact]
    public void Option_Q_focuses_search_without_typing_its_character()
    {
        Chord(Key.Q, PhysicalKey.Q, RawInputModifiers.Alt, "œ");   // macOS types "œ" for ⌥Q
        Assert.Equal(["search"], calls);
        Assert.True(string.IsNullOrEmpty(box.Text));

        Chord(Key.A, PhysicalKey.A, RawInputModifiers.None, "a");  // ordinary typing still works afterwards
        Assert.Equal("a", box.Text);
    }

    [AvaloniaFact]
    public void Alt_Q_with_no_character_does_not_eat_the_next_one()
    {
        Chord(Key.Q, PhysicalKey.Q, RawInputModifiers.Alt);         // Windows and Linux send no text for Alt+Q
        Chord(Key.B, PhysicalKey.B, RawInputModifiers.None, "b");
        Assert.Equal("b", box.Text);
    }

    [AvaloniaFact]
    public void Command_shortcuts()
    {
        Chord(Key.F, PhysicalKey.F, Cmd);
        Chord(Key.N, PhysicalKey.N, Cmd);
        Chord(Key.O, PhysicalKey.O, Cmd);
        Chord(Key.N, PhysicalKey.N, RawInputModifiers.None, "n");   // plain N is just typing
        Assert.Equal(["search", "new", "open"], calls);
        Assert.Equal("n", box.Text);
    }
}
