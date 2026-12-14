using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using LOHome.Core;

namespace LOHome.Views;

/// <summary>What the pages ask the window to do with files.</summary>
public interface IFileActions
{
    void OpenDoc(Doc d);
    /// <summary>Starts LibreOffice with "--writer", "--calc", "--impress" or "--draw".</summary>
    void Launch(string arg);
    void OpenDialog();
    void TogglePin(Doc d);
    /// <summary>The file menu: under the "..." button (<paramref name="atPointer"/> false), or where the row was right-clicked.</summary>
    void ShowFileMenu(Doc d, Control anchor, bool atPointer);
}

/// <summary>
/// The pieces the home and category pages share (WPF: Row, RowGrid, the type tiles).
/// Their look (hover, pin, "...") is in FileRows.axaml.
/// </summary>
public static class FileRows
{
    /// <summary>The list columns, from the WPF RowGrid(): tile, name, location, modified, pin, "...".</summary>
    public const string Columns = "44,4*,4*,160,36,40";

    static readonly IBrush White = Brushes.White;

    public static readonly Dictionary<string, IBrush> TileBrushes = new()
    {
        ["writer"] = new SolidColorBrush(AppInfo.WordBlue), ["calc"] = new SolidColorBrush(AppInfo.SheetGreen),
        ["impress"] = new SolidColorBrush(AppInfo.SlideOrange), ["draw"] = new SolidColorBrush(AppInfo.DrawPurple),
        ["pdf"] = new SolidColorBrush(AppInfo.PdfRed), ["open"] = new SolidColorBrush(AppInfo.OpenGray),
    };

    public static TextBlock Glyph(string glyph, double wpfSize, IBrush? brush = null, params string[] classes)
    {
        // LineHeight: a Segoe Fluent Icons line is exactly its font size tall, so the WPF rows and headers are sized by that,
        // not by the larger Fluent glyph's line.
        var t = new TextBlock
        {
            Text = glyph, FontSize = wpfSize * Icons.Scale, LineHeight = wpfSize,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };
        t.Classes.Add("icon");
        t.Classes.AddRange(classes);
        if (brush != null) t.Foreground = brush;
        return t;
    }

    public static TextBlock Text(string text, double size, string colorClass, FontWeight weight = FontWeight.Normal) => new()
    {
        Text = text, FontSize = size, FontWeight = weight, Classes = { colorClass },
        TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
    };

    static string TypeKey(string ext) => DocKind.Of(ext)?.Key ?? (ext == ".pdf" ? "pdf" : "draw");

    static string TypeGlyph(string ext) => TypeKey(ext) switch
    {
        "writer" => Icons.Document, "calc" => Icons.Table, "impress" => Icons.Slideshow, "pdf" => Icons.Pdf, _ => Icons.Edit,
    };

    /// <summary>One file: type tile, name, location (relative to <paramref name="home"/>), modified, pin and "...".</summary>
    public static Control Row(Doc d, string home, IFileActions? actions)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions(Columns), Height = 46 };

        var tile = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(5), Background = TileBrushes[TypeKey(d.Ext)],
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0),
            Child = Glyph(TypeGlyph(d.Ext), 14, White),
        };
        g.Children.Add(tile);

        var name = Text(d.Name, 14, "fg"); name.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(name, 1); g.Children.Add(name);
        var where = Text(Paths.ShortFolder(d.Folder, home), 13, "fg2"); where.Margin = new Thickness(0, 0, 12, 0);
        Grid.SetColumn(where, 2); g.Children.Add(where);
        var when = Text(Format.Friendly(d.Modified), 13, "fg2"); when.TextTrimming = TextTrimming.None;
        Grid.SetColumn(when, 3); g.Children.Add(when);

        var pin = d.Pinned ? Glyph(Icons.Pinned, 15, null, "pin", "pinned", "filled") : Glyph(Icons.Pin, 15, null, "pin");
        pin.Cursor = new Cursor(StandardCursorType.Hand);
        pin.Background = Brushes.Transparent;   // clickable across its whole box, as in WPF, not only on the glyph's ink
        ToolTip.SetTip(pin, Lang.T(d.Pinned ? "Unpin" : "Pin"));
        pin.Tapped += (_, e) => { e.Handled = true; actions?.TogglePin(d); };
        Grid.SetColumn(pin, 4); g.Children.Add(pin);

        var more = new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(5), Classes = { "more" }, Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Child = Glyph(Icons.More, 16, null, "fg"),
        };
        ToolTip.SetTip(more, Lang.T("More options"));
        more.Tapped += (_, e) => { e.Handled = true; actions?.ShowFileMenu(d, more, false); };
        // A second click soon after the first is a DoubleTapped, not a Tapped: it should still open the menu.
        more.DoubleTapped += (_, e) => { e.Handled = true; actions?.ShowFileMenu(d, more, false); };
        Grid.SetColumn(more, 5); g.Children.Add(more);

        var row = new Border { Child = g, Classes = { "row" }, Tag = d };
        ToolTip.SetTip(row, d.Path);
        row.Tapped += (_, _) => actions?.OpenDoc(d);
        row.ContextRequested += (_, e) => { e.Handled = true; actions?.ShowFileMenu(d, row, true); };
        return row;
    }

    /// <summary>The grey line under an empty list ("Nothing here yet ...").</summary>
    public static TextBlock Message(string english) =>
        new() { Text = Lang.T(english), Classes = { "fg2" }, FontSize = 13, Margin = new Thickness(4, 18, 0, 0) };
}
