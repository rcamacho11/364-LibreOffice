using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LOHome.Core;
using LOHome.Platform;
using LOHome.Views;

[assembly: AvaloniaTestApplication(typeof(LOHome.Tests.TestApp))]

namespace LOHome.Tests;

/// <summary>The real App (theme, fonts, styles) on Avalonia's headless platform: no window appears on screen.</summary>
public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp()
    {
        Os.Current ??= Os.Detect();
        return AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}

/// <summary>Records what the page asks the window to do.</summary>
sealed class FakeActions : IFileActions
{
    public readonly List<string> Calls = [];
    public Pins? Pins;
    public FileIndex? Index;
    public void OpenDoc(Doc d) => Calls.Add("open " + d.Name);
    public void Launch(string arg) => Calls.Add("launch " + arg);
    public void OpenDialog() => Calls.Add("dialog");
    public void TogglePin(Doc d) { Calls.Add("pin " + d.Name); Pins?.Toggle(d.Path); Index?.PinsChanged(); }
    public void ShowFileMenu(Doc d, Control anchor, bool atPointer) => Calls.Add((atPointer ? "context " : "menu ") + d.Name);
}

[Collection("Lang")]
public sealed class HomePageTests : IDisposable
{
    static readonly DateTime Day = DateTime.Today.AddHours(19).AddMinutes(5);
    static readonly string[] Demo = ["Budget 2027.xlsx", "Cover letter.docx", "Meeting notes.docx", "Project kickoff.pptx", "Quarterly report.docx", "Sales by region.xlsx", "Training plan.pptx"];

    readonly TempDir t = new();
    readonly FakeActions actions = new();
    readonly FileIndex index;
    readonly HomePage page;
    readonly Window window;

    public HomePageTests()
    {
        Lang.Set("en", "en");
        for (int i = 0; i < Demo.Length; i++) t.File("demo/" + Demo[i], Day.AddHours(-3 * i));   // as run-tests.ps1 makes them
        var pins = new Pins(t["pinned.txt"]).Load();
        index = new FileIndex(new FileSources { Roots = [t["demo"]], Demo = true }, new FileCache(t["cache.tsv"]), pins);
        index.RefreshNow();
        actions.Pins = pins; actions.Index = index;
        page = new HomePage();
        index.Changed += () => Dispatcher.UIThread.Post(page.Render);
        page.Attach(index, actions);
        window = new Window { Width = 1214, Height = 821, Content = new ScrollViewer { Content = page } };
        window.Show();
        Pump();
    }

    public void Dispose()
    {
        window.Close();
        index.Dispose();
        t.Dispose();
    }

    static void Pump() => Dispatcher.UIThread.RunJobs();

    T Named<T>(string name) where T : Control => page.FindControl<T>(name) ?? throw new InvalidOperationException(name);

    List<string> RowNames() =>
        Named<StackPanel>("ListHost").Children.OfType<Border>()
            .Select(r => ((Grid)r.Child!).Children.OfType<TextBlock>().First(tb => Grid.GetColumn(tb) == 1).Text!).ToList();

    string Message() => Named<StackPanel>("ListHost").Children.OfType<TextBlock>().Single().Text!;

    void Click(Control c)
    {
        Pump();
        var center = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), window) ?? throw new InvalidOperationException("not on screen");
        window.MouseMove(center);
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Pump();
    }

    void Type(string text)
    {
        var box = Named<TextBox>("Search");
        box.Focus();
        window.KeyTextInput(text);
        Pump();
    }

    void Press(Key key, PhysicalKey physical)
    {
        window.KeyPress(key, RawInputModifiers.None, physical, null);
        window.KeyRelease(key, RawInputModifiers.None, physical, null);
        Pump();
    }

    Border Row(string name) => Named<StackPanel>("ListHost").Children.OfType<Border>().First(r => RowNames()[Named<StackPanel>("ListHost").Children.IndexOf(r)] == name);

    [AvaloniaFact]
    public void Shows_the_page_and_the_recent_files_newest_first()
    {
        Assert.Equal("Search your files  (" + Os.KeyHint("Alt+Q") + ")", Named<TextBlock>("Hint").Text);
        Assert.Equal(Lang.T(Format.Greeting(DateTime.Now)), Named<TextBlock>("Greeting").Text);
        Assert.Equal(["Document", "Workbook", "Presentation", "Drawing", "Open"],
            Named<WrapPanel>("CreateCards").Children.Select(c => c.GetVisualDescendants().OfType<TextBlock>().First(tb => tb.FontWeight == Avalonia.Media.FontWeight.SemiBold).Text));
        Assert.Equal(Demo, RowNames());
        var modified = ((Grid)Row("Budget 2027.xlsx").Child!).Children.OfType<TextBlock>().First(tb => Grid.GetColumn(tb) == 3).Text;
        Assert.Equal("Today, 7:05 PM", modified);
    }

    [AvaloniaFact]
    public void Search_filters_as_you_type_esc_clears_and_enter_opens_the_first_match()
    {
        Type("report");
        Assert.Equal(["Quarterly report.docx"], RowNames());
        Assert.False(Named<TextBlock>("Hint").IsVisible);

        Type("zzz");
        Assert.Equal("No files match your search.", Message());

        Press(Key.Escape, PhysicalKey.Escape);
        Assert.Equal("", Named<TextBox>("Search").Text);
        Assert.True(Named<TextBlock>("Hint").IsVisible);
        Assert.Equal(7, RowNames().Count);

        Type("sales");
        Press(Key.Enter, PhysicalKey.Enter);
        Assert.Equal(["open Sales by region.xlsx"], actions.Calls);
    }

    [AvaloniaFact]
    public void Tabs_switch_between_recent_pinned_and_my_files()
    {
        var tabs = Named<StackPanel>("Tabs").Children.OfType<Border>().ToList();
        Click(tabs[1]);
        Assert.Equal("pinned", page.View);
        Assert.Contains("selected", tabs[1].Classes);
        Assert.DoesNotContain("selected", tabs[0].Classes);
        Assert.Equal("Pin files you use often: right-click a file, or click its pin.", Message());

        Click(tabs[2]);
        Assert.Equal("mine", page.View);
        Assert.Equal(7, RowNames().Count);
    }

    [AvaloniaFact]
    public void Clicking_the_pin_pins_without_opening_and_the_file_shows_in_pinned()
    {
        var row = Row("Meeting notes.docx");
        window.MouseMove(row.TranslatePoint(new Point(10, 10), window)!.Value);   // hover shows the pin
        Pump();
        var pin = ((Grid)row.Child!).Children.OfType<TextBlock>().Single(tb => tb.Classes.Contains("pin"));
        Click(pin);
        Assert.Equal(["pin Meeting notes.docx"], actions.Calls);   // and no "open"

        page.SetView("pinned");
        Pump();
        Assert.Equal(["Meeting notes.docx"], RowNames());
        var pinned = ((Grid)Row("Meeting notes.docx").Child!).Children.OfType<TextBlock>().Single(tb => tb.Classes.Contains("pin"));
        Assert.Contains("pinned", pinned.Classes);
    }

    [AvaloniaFact]
    public void Clicking_a_row_opens_it_and_cards_start_libreoffice()
    {
        Click(Row("Cover letter.docx"));
        var cards = Named<WrapPanel>("CreateCards").Children.OfType<Control>().ToList();
        Click(cards[1]);
        Click(cards[4]);
        Assert.Equal(["open Cover letter.docx", "launch --calc", "dialog"], actions.Calls);
    }

    [AvaloniaFact]
    public void The_more_button_asks_for_the_file_menu_without_opening()
    {
        var row = Row("Training plan.pptx");
        window.MouseMove(row.TranslatePoint(new Point(10, 10), window)!.Value);
        Pump();
        Click(((Grid)row.Child!).Children.OfType<Border>().Single(b => b.Classes.Contains("more")));
        Assert.Equal(["menu Training plan.pptx"], actions.Calls);
    }

    [AvaloniaFact]
    public void A_file_added_on_disk_appears_after_a_refresh()
    {
        t.File("demo/ZZ-speedtest.docx", Day.AddHours(1));   // newer than every demo file, at any time of day
        Assert.True(index.RefreshNow());
        Pump();
        Assert.Equal("ZZ-speedtest.docx", RowNames()[0]);
    }

    [AvaloniaFact]
    public void Spanish_labels()
    {
        Lang.Set("es", "es");
        var es = new HomePage();
        Assert.Equal("Buscar en tus archivos  (" + Os.KeyHint("Alt+Q") + ")", es.FindControl<TextBlock>("Hint")!.Text);
        Assert.Equal("Crear nuevo", es.FindControl<TextBlock>("CreateHeader")!.Text);
        Assert.Equal("Ubicación", es.FindControl<TextBlock>("LocationHeader")!.Text);
        Assert.Equal(["Recientes", "Anclados", "Mis archivos"],
            es.FindControl<StackPanel>("Tabs")!.Children.OfType<Border>().Select(b => ((TextBlock)b.Child!).Text));
    }
}
