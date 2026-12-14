using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using LOHome.Core;

namespace LOHome.Views;

/// <summary>The window's dialogs, behind an interface so UI tests can answer them.</summary>
public interface IDialogs
{
    Task Alert(string message);
    Task<bool> Confirm(string title, string message, string okText, bool danger);
    /// <summary>A one-line text prompt; null when cancelled.</summary>
    Task<string?> Prompt(string title, string label, string value, string okText);
}

/// <summary>The real dialogs, owned by a window.</summary>
public sealed class WindowDialogs(Window owner) : IDialogs
{
    public Task Alert(string message) => Dialog.Alert(owner, message);
    public Task<bool> Confirm(string title, string message, string okText, bool danger) => Dialog.Confirm(owner, title, message, okText, danger);
    public Task<string?> Prompt(string title, string label, string value, string okText) => Dialog.Prompt(owner, title, label, value, okText);
}

/// <summary>
/// Themed replacement for a system message box (WPF: ShowDialog, Alert, Confirm): same colors, corners and buttons
/// as the rest of the app. Card 460 wide, padding 24,20,24,16; title 17 SemiBold; message 13 with 19 line height.
/// </summary>
public static class Dialog
{
    static readonly IBrush WarnBrush = new SolidColorBrush(Color.Parse("#F2A600"));
    static readonly IBrush DangerIcon = new SolidColorBrush(Color.Parse("#E84B3C"));
    static readonly IBrush DangerButton = new SolidColorBrush(Color.Parse("#C42B1C"));
    static readonly IBrush Primary = new SolidColorBrush(AppInfo.WordBlue);

    public static Task Alert(Window owner, string message) =>
        Show(owner, Icons.Warning, WarnBrush, AppInfo.Name, message, Lang.T("OK"), null, false);

    public static Task<bool> Confirm(Window owner, string title, string message, string okText, bool danger) =>
        Show(owner, danger ? Icons.Delete : Icons.Info, danger ? DangerIcon : Primary, title, message, okText, Lang.T("Cancel"), danger);

    /// <summary>
    /// A button that is just a rounded border around its text (WPF: PlainTemplate). The presenter isn't named
    /// PART_ContentPresenter, so Fluent's hover and pressed colors don't apply.
    /// </summary>
    public static readonly IControlTemplate PlainTemplate = new FuncControlTemplate<Button>((b, _) => new ContentPresenter
    {
        Name = "PART_Plain",
        [!ContentPresenter.ContentProperty] = b[!ContentControl.ContentProperty],
        [!ContentPresenter.BackgroundProperty] = b[!TemplatedControl.BackgroundProperty],
        [!ContentPresenter.BorderBrushProperty] = b[!TemplatedControl.BorderBrushProperty],
        [!ContentPresenter.BorderThicknessProperty] = b[!TemplatedControl.BorderThicknessProperty],
        [!ContentPresenter.CornerRadiusProperty] = b[!TemplatedControl.CornerRadiusProperty],
        [!ContentPresenter.PaddingProperty] = b[!TemplatedControl.PaddingProperty],
        [!ContentPresenter.ForegroundProperty] = b[!TemplatedControl.ForegroundProperty],
        [!ContentPresenter.HorizontalContentAlignmentProperty] = b[!ContentControl.HorizontalContentAlignmentProperty],
    });

    static T Res<T>(this T c, AvaloniaProperty p, string key) where T : Control
    {
        c.Bind(p, c.GetResourceObservable(key));
        return c;
    }

    /// <summary>WPF: Btn. Padding 14,6, margin 0,0,8,8, text 13, radius 5; primary is white on Writer blue, else Fg on CardHover.</summary>
    public static Button Btn(string text, bool primary)
    {
        var b = new Button
        {
            Content = text, Padding = new Thickness(14, 6), Margin = new Thickness(0, 0, 8, 8), FontSize = 13,
            CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1), Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalContentAlignment = HorizontalAlignment.Center, Template = PlainTemplate,
        };
        b.Res(Button.BorderBrushProperty, "Line");
        if (primary) { b.Foreground = Brushes.White; b.Background = Primary; b.Classes.Add("primary"); }
        else b.Res(Button.ForegroundProperty, "Fg").Res(Button.BackgroundProperty, "CardHover");
        return b;
    }

    /// <summary>
    /// WPF: Prompt. A 440-wide window on Bg: the label (13, 8 below), a text box (14, padding 6,4, on Card) with the
    /// text selected, then the OK and Cancel buttons on the right, 16 below. Enter accepts, Esc cancels.
    /// </summary>
    public static async Task<string?> Prompt(Window owner, string title, string label, string value, string okText)
    {
        var w = new Window
        {
            Title = title, Width = 440, CanResize = false, SizeToContent = SizeToContent.Height, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = owner.FontFamily, RequestedThemeVariant = owner.ActualThemeVariant,
        };
        w.Res(Window.BackgroundProperty, "Bg");
        var sp = new StackPanel { Margin = new Thickness(20) };
        sp.Children.Add(new TextBlock { Text = label, FontSize = 13, Margin = new Thickness(0, 0, 0, 8) }.Res(TextBlock.ForegroundProperty, "Fg"));
        var tb = new TextBox { Text = value, FontSize = 14, Padding = new Thickness(6, 4), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
        tb.Res(TextBox.BackgroundProperty, "Card").Res(TextBox.ForegroundProperty, "Fg").Res(TextBox.CaretBrushProperty, "Fg").Res(TextBox.BorderBrushProperty, "Line");
        sp.Children.Add(tb);
        string? result = null;
        var ok = Btn(okText, true);
        ok.Click += (_, _) => { result = tb.Text ?? ""; w.Close(); };
        ok.IsDefault = true;
        var cancel = Btn(Lang.T("Cancel"), false);
        cancel.Margin = new Thickness(0, 0, 0, 8);
        cancel.Click += (_, _) => w.Close();
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        row.Children.Add(ok); row.Children.Add(cancel);
        sp.Children.Add(row);
        w.Content = sp;
        w.KeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); };
        w.Opened += (_, _) => { tb.Focus(); tb.SelectAll(); };
        await w.ShowDialog(owner);
        return result;
    }

    /// <summary>The Alert/Confirm window, without showing it: for LOHOME_TEST_DIALOG snapshots.</summary>
    internal static Window? Last { get; private set; }

    static async Task<bool> Show(Window owner, string glyph, IBrush glyphBrush, string title, string message, string okText, string? cancelText, bool danger)
    {
        var w = new Window
        {
            Title = AppInfo.Name, CanResize = false, SizeToContent = SizeToContent.WidthAndHeight, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = owner.FontFamily, RequestedThemeVariant = owner.ActualThemeVariant,
        };
        w.Res(Window.BackgroundProperty, "Card");

        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        var icon = new TextBlock { Text = glyph, FontFamily = new FontFamily(Icons.RegularFont), FontSize = 22 * Icons.Scale, Foreground = glyphBrush, Margin = new Thickness(0, 1, 14, 0), VerticalAlignment = VerticalAlignment.Top };
        Grid.SetRowSpan(icon, 2); g.Children.Add(icon);
        var tt = new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) }.Res(TextBlock.ForegroundProperty, "Fg");
        Grid.SetColumn(tt, 1); g.Children.Add(tt);
        var mt = new TextBlock { Text = message, FontSize = 13, TextWrapping = TextWrapping.Wrap, LineHeight = 19 }.Res(TextBlock.ForegroundProperty, "Fg2");
        Grid.SetColumn(mt, 1); Grid.SetRow(mt, 1); g.Children.Add(mt);

        bool result = false;
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
        var ok = Btn(okText, true);
        ok.MinWidth = 96;
        if (danger) { ok.Background = DangerButton; ok.BorderBrush = DangerButton; }
        ok.Click += (_, _) => { result = true; w.Close(); };
        row.Children.Add(ok);
        Button focus = ok;
        if (cancelText != null)
        {
            var c = Btn(cancelText, false);
            c.MinWidth = 96;
            c.Margin = new Thickness(0, 0, 0, 8);
            c.Click += (_, _) => w.Close();
            row.Children.Add(c);
            if (danger) focus = c;   // a destructive action is never the default
        }
        else ok.Margin = new Thickness(0, 0, 0, 8);
        focus.IsDefault = true;
        Grid.SetColumnSpan(row, 2); Grid.SetRow(row, 2); g.Children.Add(row);

        w.Content = new Border { Padding = new Thickness(24, 20, 24, 16), Width = 460, Child = g };
        w.KeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); };
        w.Opened += (_, _) => focus.Focus();
        Last = w;
        await w.ShowDialog(owner);
        return result;
    }
}
