using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using LOHome.Core;
using LOHome.Platform;

namespace LOHome.Views;

/// <summary>The home page: search, greeting, Create new cards, and the Recent / Pinned / My files list.</summary>
public partial class HomePage : UserControl
{
    readonly List<Border> tabs = [];
    FileIndex? index;
    IFileActions? actions;

    /// <summary>"recent", "pinned" or "mine".</summary>
    public string View { get; private set; } = "recent";

    public HomePage()
    {
        InitializeComponent();

        Hint.Text = Lang.T("Search your files  (Alt+Q)").Replace("Alt+Q", Os.KeyHint("Alt+Q"));
        Greeting.Text = Lang.T(Format.Greeting(DateTime.Now));
        CreateHeader.Text = Lang.T("Create new");
        NameHeader.Text = Lang.T("Name");
        LocationHeader.Text = Lang.T("Location");
        ModifiedHeader.Text = Lang.T("Modified");

        CreateCards.Children.Add(CreateCard(Icons.Document, "Document", "Blank document", "writer", "--writer"));
        CreateCards.Children.Add(CreateCard(Icons.Table, "Workbook", "Blank workbook", "calc", "--calc"));
        CreateCards.Children.Add(CreateCard(Icons.Slideshow, "Presentation", "Blank presentation", "impress", "--impress"));
        CreateCards.Children.Add(CreateCard(Icons.Edit, "Drawing", "Blank drawing", "draw", "--draw"));
        CreateCards.Children.Add(CreateCard(Icons.OpenFile, "Open", Os.Current.Name == "Windows" ? "Browse this PC" : "Browse your files", "open", null));

        Tabs.Children.Add(Tab("Recent", "recent"));
        Tabs.Children.Add(Tab("Pinned", "pinned"));
        Tabs.Children.Add(Tab("My files", "mine"));

        Search.TextChanged += (_, _) => { Hint.IsVisible = string.IsNullOrEmpty(Search.Text); Render(); };
        Search.AddHandler(KeyDownEvent, OnSearchKey, RoutingStrategies.Tunnel);
        SetView("recent");
    }

    public void Attach(FileIndex index, IFileActions actions)
    {
        this.index = index; this.actions = actions;
        Render();
    }

    public void SetView(string view)
    {
        View = view;
        foreach (var t in tabs) t.Classes.Set("selected", (string?)t.Tag == view);
        Render();
    }

    public void FocusSearch()
    {
        Search.Focus();
        Search.SelectAll();
    }

    void OnSearchKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Search.Text = ""; e.Handled = true; }
        else if (e.Key == Key.Enter && index != null)
        {
            var first = index.Filter(Search.Text ?? "", View);
            if (first.Count > 0) actions?.OpenDoc(first[0]);
            e.Handled = true;
        }
    }

    /// <summary>Redraws the list (after a scan, a search keystroke, a tab change or a pin).</summary>
    public void Render()
    {
        ListHost.Children.Clear();
        if (index == null) return;
        var query = Search.Text ?? "";
        var items = index.Filter(query, View);
        if (items.Count == 0)
        {
            var msg = query.Trim().Length > 0 ? "No files match your search."
                    : View == "pinned" ? "Pin files you use often: right-click a file, or click its pin."
                    : "Files you open in LibreOffice will show up here.";
            ListHost.Children.Add(FileRows.Message(msg));
            return;
        }
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var d in items) ListHost.Children.Add(FileRows.Row(d, home, actions));
    }

    // ---------------- pieces (WPF: CreateCard, Tab; rows are FileRows.Row) ----------------

    Border CreateCard(string glyph, string title, string sub, string tint, string? arg)
    {
        var text = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(FileRows.Text(Lang.T(title), 14, "fg", FontWeight.SemiBold));
        text.Children.Add(FileRows.Text(Lang.T(sub), 12, "fg2"));
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(8), Background = FileRows.TileBrushes[tint], Child = FileRows.Glyph(glyph, 22, Brushes.White) });
        row.Children.Add(text);
        var card = new Border { Child = row, Classes = { "card" } };
        card.Tapped += (_, _) => { if (arg == null) actions?.OpenDialog(); else actions?.Launch(arg); };
        return card;
    }

    Border Tab(string label, string key)
    {
        var tab = new Border { Tag = key, Classes = { "tab" }, Child = new TextBlock { Text = Lang.T(label), FontSize = 14, Classes = { "fg" } } };
        tab.Tapped += (_, _) => SetView(key);
        tabs.Add(tab);
        return tab;
    }
}
