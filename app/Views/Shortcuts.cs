using System;
using Avalonia.Input;
using Avalonia.Interactivity;
using LOHome.Platform;

namespace LOHome.Views;

/// <summary>
/// The window's keyboard shortcuts: Alt+Q / Ctrl+F search, Ctrl+N new file, Ctrl+O open
/// (⌥Q, ⌘F, ⌘N and ⌘O on macOS). Handled before the focused control sees the key.
/// </summary>
public sealed class Shortcuts
{
    readonly Action search, newFile, open;
    readonly KeyModifiers cmd = Os.Current.UsesCommandKey ? KeyModifiers.Meta : KeyModifiers.Control;
    bool swallowText;

    public Shortcuts(InputElement window, Action search, Action newFile, Action open)
    {
        this.search = search; this.newFile = newFile; this.open = open;
        window.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.KeyUpEvent, (_, _) => swallowText = false, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
    }

    void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if ((e.Key == Key.Q && e.KeyModifiers == KeyModifiers.Alt) || (e.Key == Key.F && e.KeyModifiers == cmd))
        {
            search();
            // On macOS, ⌥Q also types "œ" into whatever has focus (the search box we just focused): drop that text.
            swallowText = e.KeyModifiers == KeyModifiers.Alt;
            e.Handled = true;
        }
        else if (e.Key == Key.N && e.KeyModifiers == cmd) { newFile(); e.Handled = true; }
        else if (e.Key == Key.O && e.KeyModifiers == cmd) { open(); e.Handled = true; }
    }

    void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (!swallowText) return;
        swallowText = false;
        e.Handled = true;
    }
}
