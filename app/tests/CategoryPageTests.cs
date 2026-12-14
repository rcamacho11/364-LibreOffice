using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using LOHome.Core;
using LOHome.Platform;
using LOHome.Views;

namespace LOHome.Tests;

/// <summary>The real main window on the headless platform, with the 7 sample files and a fake soffice.</summary>
[Collection("Lang")]
public sealed class CategoryPageTests : IDisposable
{
    static readonly DateTime Day = DateTime.Today.AddHours(19).AddMinutes(5);
    static readonly string[] Demo = ["Budget 2027.xlsx", "Cover letter.docx", "Meeting notes.docx", "Project kickoff.pptx", "Quarterly report.docx", "Sales by region.xlsx", "Training plan.pptx"];

    readonly TempDir t = new();
    readonly List<string> launched = [];
    MainWindow? window;

    public CategoryPageTests()
    {
        Lang.Set("en", "en");
        for (int i = 0; i < Demo.Length; i++) t.File("demo/" + Demo[i], Day.AddHours(-3 * i));   // as run-tests.ps1 makes them
    }

    MainWindow Open(params string[] args)
    {
        var pins = new Pins(t["pinned.txt"]).Load();
        window = new MainWindow(new WindowDeps
        {
            Pins = pins, Sources = new FileSources { Roots = [t["demo"]], Demo = true }, Args = ["364LibreOffice", .. args],
            Start = launched.Add, CacheFile = t["cache.tsv"], DataDir = t["data"],
        });
        window.Show();
        Pump();
        return window;
    }

    public void Dispose()
    {
        window?.Close();
        t.Dispose();
    }

    static void Pump() => Dispatcher.UIThread.RunJobs();

    /// <summary>Waits for the first background scan (started when the window opens) to reach the page.</summary>
    void WaitForRows(int count)
    {
        for (int i = 0; i < 300 && Rows().Count != count; i++) { Thread.Sleep(10); Pump(); }
        Assert.Equal(count, Rows().Count);
    }

    MainWindow W => window ?? throw new InvalidOperationException("call Open first");
    CategoryPage Page => W.FindControl<CategoryPage>("Category")!;
    T Named<T>(string name) where T : Control => Page.FindControl<T>(name) ?? throw new InvalidOperationException(name);

    List<string> Rows() =>
        Named<StackPanel>("ListHost").Children.OfType<Border>()
            .Select(r => ((Grid)r.Child!).Children.OfType<TextBlock>().First(tb => Grid.GetColumn(tb) == 1).Text!).ToList();

    RailItem Rail(string key) => W.GetLogicalDescendants().OfType<RailItem>().Single(r => r.Key == key);

    void Click(Control c)
    {
        Pump();
        var center = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), W) ?? throw new InvalidOperationException("not on screen");
        W.MouseMove(center);
        W.MouseDown(center, MouseButton.Left);
        W.MouseUp(center, MouseButton.Left);
        Pump();
    }

    void CtrlN()
    {
        var mods = Os.Current.UsesCommandKey ? RawInputModifiers.Meta : RawInputModifiers.Control;
        W.KeyPress(Key.N, mods, PhysicalKey.N, null);
        W.KeyRelease(Key.N, mods, PhysicalKey.N, null);
        Pump();
    }

    [AvaloniaFact]
    public void Show_writer_opens_the_documents_page_with_only_word_files_newest_first()
    {
        Open("--show=writer");
        WaitForRows(3);
        Assert.True(Page.IsVisible);
        Assert.False(W.FindControl<ScrollViewer>("MainScroll")!.IsVisible);
        Assert.Equal("Documents", Named<TextBlock>("Title").Text);
        Assert.Equal(["Cover letter.docx", "Meeting notes.docx", "Quarterly report.docx"], Rows());
        Assert.True(Rail("writer").IsSelected);
        Assert.False(Rail("recent").IsSelected);
        Assert.Same(DocKind.Writer, W.CurrentKind);
    }

    [AvaloniaFact]
    public void The_plus_button_has_the_app_color_and_tooltip_and_makes_a_new_file()
    {
        Open("--show=impress");
        WaitForRows(2);
        var fab = Named<Border>("Fab");
        Assert.Equal(60, fab.Bounds.Width);
        Assert.Equal(60, fab.Bounds.Height);
        Assert.Equal(AppInfo.SlideOrange, ((ISolidColorBrush)fab.Background!).Color);
        Assert.Equal("New presentation", ToolTip.GetTip(fab));
        Assert.Equal(1, fab.BoxShadow.Count);   // the drop shadow
        // It floats over the page's bottom-right corner, 36 from the right and 32 from the bottom.
        var corner = fab.TranslatePoint(new Point(60, 60), Page)!.Value;
        Assert.Equal(Page.Bounds.Width - 36, corner.X, 1);
        Assert.Equal(Page.Bounds.Height - 32, corner.Y, 1);

        Click(fab);
        Assert.Equal(["--impress"], launched);
    }

    [AvaloniaFact]
    public void Ctrl_N_makes_the_current_page_kind_and_writer_on_home()
    {
        Open();
        CtrlN();                                         // home: Writer, as before
        Click(Rail("calc"));
        CtrlN();
        Click(Rail("draw"));
        CtrlN();
        Click(Rail("recent"));
        CtrlN();
        Assert.Equal(["--writer", "--calc", "--draw", "--writer"], launched);
    }

    [AvaloniaFact]
    public void Rail_items_switch_pages_and_the_list_follows()
    {
        Open();
        Click(Rail("calc"));
        WaitForRows(2);
        Assert.Equal("Workbooks", Named<TextBlock>("Title").Text);
        Assert.Equal(["Budget 2027.xlsx", "Sales by region.xlsx"], Rows());
        Assert.Equal(AppInfo.SheetGreen, ((ISolidColorBrush)Named<Border>("Fab").Background!).Color);

        Click(Rail("draw"));
        Assert.Equal("Drawings", Named<TextBlock>("Title").Text);
        Assert.Equal("Nothing here yet. Click + to create your first one.",
            Named<StackPanel>("ListHost").Children.OfType<TextBlock>().Single().Text);

        Click(Rail("mine"));
        Assert.False(Page.IsVisible);
        Assert.Null(W.CurrentKind);
        Assert.True(Rail("mine").IsSelected);
    }

    [AvaloniaFact]
    public void Rows_open_files_and_a_new_file_on_disk_appears_on_its_page()
    {
        Open("--show=writer");
        WaitForRows(3);
        t.File("demo/ZZ-speedtest.docx", Day.AddHours(1));   // newer than every demo file, at any time of day
        t.File("demo/Ignored.xlsx", DateTime.Now.AddHours(1));   // another kind: not on this page
        WaitForRows(4);
        Assert.Equal("ZZ-speedtest.docx", Rows()[0]);

        Click(Named<StackPanel>("ListHost").Children.OfType<Border>().Last());
        Assert.Equal([Path.Combine(t["demo"], "Quarterly report.docx")], launched);
    }

    [AvaloniaFact]
    public void Pinning_on_a_category_page_redraws_it()
    {
        Open("--show=writer");
        WaitForRows(3);
        var row = Named<StackPanel>("ListHost").Children.OfType<Border>().First();
        W.MouseMove(row.TranslatePoint(new Point(10, 10), W)!.Value);
        Pump();
        Click(((Grid)row.Child!).Children.OfType<TextBlock>().Single(tb => tb.Classes.Contains("pin")));
        var pin = ((Grid)Named<StackPanel>("ListHost").Children.OfType<Border>().First().Child!).Children.OfType<TextBlock>().Single(tb => tb.Classes.Contains("pin"));
        Assert.Contains("pinned", pin.Classes);
        Assert.Empty(launched);   // the pin doesn't open the file
    }

    [AvaloniaFact]
    public void Spanish_labels()
    {
        Lang.Set("es", "es");
        Open("--show=calc");
        WaitForRows(2);
        Assert.Equal("Libros", Named<TextBlock>("Title").Text);
        Assert.Equal("Ubicación", Named<TextBlock>("LocationHeader").Text);
        Assert.Equal("Libro nuevo", ToolTip.GetTip(Named<Border>("Fab")));
        Click(Rail("draw"));
        Assert.Equal("Todavía no hay nada aquí. Haz clic en + para crear el primero.",
            Named<StackPanel>("ListHost").Children.OfType<TextBlock>().Single().Text);
    }
}
