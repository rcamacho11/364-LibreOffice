using System;
using Avalonia.Controls;
using Avalonia.Input;
using LOHome.Core;

namespace LOHome.Views;

/// <summary>The Writer, Calc, Impress or Draw page: a title, that kind's files, and a round + button that makes a new one.</summary>
public partial class CategoryPage : UserControl
{
    FileIndex? index;
    IFileActions? actions;

    /// <summary>The kind shown; set by <see cref="Show"/>.</summary>
    public DocKind Kind { get; private set; } = DocKind.Writer;

    public CategoryPage()
    {
        InitializeComponent();
        NameHeader.Text = Lang.T("Name");
        LocationHeader.Text = Lang.T("Location");
        ModifiedHeader.Text = Lang.T("Modified");
        Fab.Tapped += (_, _) => actions?.Launch(Kind.Arg);
        Show(DocKind.Writer);
    }

    public void Attach(FileIndex index, IFileActions actions)
    {
        this.index = index; this.actions = actions;
        Render();
    }

    /// <summary>Switches to a kind's page, scrolled to the top (WPF: ShowCategory).</summary>
    public void Show(DocKind kind)
    {
        Kind = kind;
        Title.Text = Lang.T(kind.Title);
        Fab.Background = FileRows.TileBrushes[kind.Key];
        ToolTip.SetTip(Fab, Lang.T(kind.NewLabel));
        Scroll.Offset = default;
        Render();
    }

    /// <summary>Redraws the list (WPF: RenderCategory).</summary>
    public void Render()
    {
        ListHost.Children.Clear();
        if (index == null) return;
        var items = index.OfKind(Kind);
        if (items.Count == 0) { ListHost.Children.Add(FileRows.Message("Nothing here yet. Click + to create your first one.")); return; }
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var d in items) ListHost.Children.Add(FileRows.Row(d, home, actions));
    }
}
