using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using LOHome.Core;
using LOHome.Platform;
using LOHome.Views;

namespace LOHome.Tests;

[Collection("Lang")]
public sealed class SettingsPageTests : IDisposable
{
    readonly TempDir t = new();
    readonly List<string> launched = [];
    readonly List<string> themes = [];
    FakePlatform os = new();
    SettingsPage? page;

    public SettingsPageTests() => Lang.Set("en", "en");

    public void Dispose() => t.Dispose();

    const string Profile = """
        <?xml version="1.0" encoding="UTF-8"?>
        <oor:items xmlns:oor="http://openoffice.org/2001/registry">
        {0}
        </oor:items>
        """;

    SettingsPage Make(string osName = "Windows", string profileItems = "", string? theme = null, Action<FakePlatform>? setup = null)
    {
        os = new FakePlatform(osName);
        setup?.Invoke(os);
        var xcu = t.File("lo/user/registrymodifications.xcu", content: Profile.Replace("{0}", profileItems));
        var settings = new SettingsFile(t["data/settings.txt"]);
        if (theme != null) settings.Write("theme", theme);
        page = new SettingsPage(new SettingsContext
        {
            Platform = os, Profile = new LoProfile(xcu), Settings = settings, Launch = launched.Add, ThemeChanged = themes.Add,
            OfficeFiles = t["Office Files"],
        });
        var w = new Window { Width = 1214, Height = 821, Content = new ScrollViewer { Content = page } };
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return page;
    }

    IEnumerable<TextBlock> Texts() => page!.GetLogicalDescendants().OfType<TextBlock>();
    IEnumerable<string> AllText() => Texts().Select(x => x.Text ?? "");
    Button Button(string label) => page!.GetLogicalDescendants().OfType<Button>().Single(b => (string?)b.Content == label);
    List<string> ButtonLabels() => page!.GetLogicalDescendants().OfType<Button>().Select(b => (string)b.Content!).ToList();
    RadioButton Radio(string key) => page!.GetLogicalDescendants().OfType<RadioButton>().Single(r => (string?)r.Tag == key);
    static void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

    [AvaloniaFact]
    public void Sections_in_the_wpf_order()
    {
        Make();
        Assert.Equal("Settings", page!.FindControl<TextBlock>("Title")!.Text);
        Assert.Equal(["Appearance", "Language", "AutoSave", "LibreOffice", "Where your files are saved", "Updates", "Keyboard shortcuts (same as Microsoft Office)"],
            page.GetLogicalDescendants().OfType<Border>().Where(b => b.Classes.Contains("section")).Select(b => (string)b.Tag!));
        Assert.Contains(AppInfo.Name + " " + AppInfo.Version, AllText());
    }

    [AvaloniaFact]
    public void Theme_choice_is_saved_and_applied()
    {
        Make(theme: "light");
        Assert.True(Radio("light").IsChecked);
        Radio("dark").IsChecked = true;
        Assert.Equal(["dark"], themes);
        Assert.Equal("dark", new SettingsFile(t["data/settings.txt"]).Read("theme", ""));
        Radio("dark").IsChecked = true;   // no change, nothing to do
        Assert.Equal(["dark"], themes);
    }

    [AvaloniaTheory]
    [InlineData("Windows", "Follow Windows", " (follows Windows)", "Windows language settings")]
    [InlineData("macOS", "Follow macOS", " (follows macOS)", "macOS language settings")]
    [InlineData("Linux", "Follow the system", " (follows the system)", null)]
    public void Wording_follows_the_os(string osName, string follow, string follows, string? languageButton)
    {
        Make(osName);
        Assert.Equal(follow, Radio("system").Content);
        Assert.Contains(AllText(), s => s.StartsWith("Current language: ") && s.EndsWith(follows));
        if (languageButton != null)
        {
            Press(Button(languageButton));
            Assert.Equal(["language settings"], os.Calls);
            Assert.DoesNotContain(Button("Choose in LibreOffice").Classes, c => c == "primary");
        }
        else Assert.Contains("primary", Button("Choose in LibreOffice").Classes);   // the only button, so the main one
        Press(Button("Choose in LibreOffice"));
        Assert.Equal([".uno:OptionsTreeDialog"], launched);
    }

    [AvaloniaFact]
    public void Language_chosen_in_libreoffice_says_so()
    {
        Make(profileItems: """<item oor:path="/org.openoffice.Office.Linguistic/General"><prop oor:name="UILocale" oor:op="fuse"><value>en-US</value></prop></item>""");
        Assert.Contains("Current language: English (United States) (chosen in LibreOffice)", AllText());
    }

    [AvaloniaFact]
    public void AutoSave_reads_libreoffice_settings()
    {
        Make();
        Assert.Contains("AutoSave is on. Your open files are saved automatically every minute, in all LibreOffice apps.", AllText());
        Make(profileItems: """<item oor:path="/org.openoffice.Office.Recovery/AutoSave"><prop oor:name="TimeIntervall" oor:op="fuse"><value>5</value></prop></item>""");
        Assert.Contains("AutoSave is on. Your open files are saved automatically every 5 minutes, in all LibreOffice apps.", AllText());
        Make(profileItems: """<item oor:path="/org.openoffice.Office.Recovery/AutoSave"><prop oor:name="UserAutoSaveEnabled" oor:op="fuse"><value>false</value></prop></item>""");
        Assert.Contains("AutoSave is off. Turn it on in LibreOffice settings › Load/Save › General.", AllText());
    }

    [AvaloniaFact]
    public void LibreOffice_buttons_start_its_dialogs()
    {
        Make();
        Press(Button("Open LibreOffice settings"));
        Press(Button("Add-ons (extensions)"));
        Press(Button("Classic start screen"));
        Assert.Equal([".uno:OptionsTreeDialog", ".uno:ExtensionManager", ""], launched);
    }

    [AvaloniaFact]
    public void Folder_buttons_make_and_open_office_files()
    {
        Make();
        Press(Button("Workbooks"));
        Press(Button("Open Office Files"));
        Assert.True(Directory.Exists(t["Office Files/Workbooks"]));
        Assert.Equal(["folder " + t["Office Files/Workbooks"], "folder " + t["Office Files"]], os.Calls);
    }

    [AvaloniaFact]
    public async Task Windows_updates_show_the_last_check_and_check_now()
    {
        Make();
        Assert.Equal("Last check: not yet run.", page!.UpdateStatus!.Text);

        var log = t.File("update.log", content: "2020-03-04 08:15  You have the latest version of LibreOffice.\n\n");
        Make(setup: o => o.UpdateLog = log);
        await page!.Pending;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("LibreOffice version 25.8.3.2", page.VersionLine.Text);
        Assert.Equal("Last check: " + Format.Friendly(new DateTime(2020, 3, 4, 8, 15, 0)) + "  ·  You have the latest version of LibreOffice.", page.UpdateStatus!.Text);

        os.Running = true;
        Press(page!.CheckButton!);
        Assert.Equal("Please close all LibreOffice windows first, then click \"Check for updates now\" again.", page.UpdateStatus!.Text);
        Assert.DoesNotContain("check updates", os.Calls);

        os.Running = false;
        Press(page.CheckButton!);
        Assert.False(page.CheckButton!.IsEnabled);
        await page.Pending;
        for (int i = 0; i < 100 && !page.CheckButton.IsEnabled; i++) { Thread.Sleep(10); Dispatcher.UIThread.RunJobs(); }
        Assert.Equal("You have the latest version of LibreOffice.", page.UpdateStatus.Text);
        Assert.True(page.CheckButton.IsEnabled);
    }

    [AvaloniaTheory]
    [InlineData("macOS", "LibreOffice checks for updates by itself and tells you when a new version is ready.")]
    [InlineData("Linux", "LibreOffice is updated with the rest of your system, through your system's software updates.")]
    public void Other_systems_explain_how_libreoffice_updates(string osName, string note)
    {
        Make(osName);
        Assert.Contains(note, AllText());
        Assert.Null(page!.CheckButton);
        Assert.DoesNotContain("Check for updates now", ButtonLabels());
    }

    [AvaloniaFact]
    public void Shortcuts_follow_the_language_and_the_os()
    {
        Make();
        var keys = page!.GetLogicalDescendants().OfType<Grid>().Single(g => g.Name == "Shortcuts").Children.OfType<TextBlock>()
            .Where(x => Grid.GetColumn(x) == 0).Select(x => x.Text).ToList();
        Assert.Equal(17, keys.Count);
        Assert.Equal(Os.KeyHint("Ctrl+B / Ctrl+I / Ctrl+U"), keys[3]);
        Lang.Set("es", "es");
        Make();
        keys = page!.GetLogicalDescendants().OfType<Grid>().Single(g => g.Name == "Shortcuts").Children.OfType<TextBlock>()
            .Where(x => Grid.GetColumn(x) == 0).Select(x => x.Text).ToList();
        Assert.Equal(Os.KeyHint("Ctrl+N / Ctrl+K / Ctrl+S"), keys[3]);   // Negrita, Cursiva, Subrayado
    }

    [AvaloniaFact]
    public void Spanish_labels()
    {
        Lang.Set("es", "es");
        Make("macOS");
        Assert.Equal("Configuración", page!.FindControl<TextBlock>("Title")!.Text);
        Assert.Equal("Igual que macOS", Radio("system").Content);
        Assert.Contains("Configuración de idioma de macOS", ButtonLabels());
        Assert.Contains("LibreOffice busca actualizaciones por sí mismo y te avisa cuando hay una versión nueva.", AllText());
    }
}

/// <summary>The settings page inside the real window: the rail, --settings, and the live theme switch.</summary>
[Collection("Lang")]
public sealed class SettingsWindowTests : IDisposable
{
    readonly TempDir t = new();

    public SettingsWindowTests() => Lang.Set("en", "en");

    public void Dispose()
    {
        if (Application.Current is { } app) app.RequestedThemeVariant = ThemeVariant.Default;
        t.Dispose();
    }

    MainWindow Open(params string[] args)
    {
        var w = new MainWindow(new WindowDeps
        {
            Pins = new Pins(t["p.txt"]), Sources = new FileSources { Roots = [t.Path], Demo = true }, Args = ["x", .. args],
            CacheFile = t["c.tsv"], Platform = new FakePlatform(), Dialogs = _ => new FakeDialogs(), DataDir = t["data"],
            Profile = new LoProfile(t["none.xcu"]), Settings = new SettingsFile(t["settings.txt"]),
        });
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    [AvaloniaFact]
    public void Settings_argument_and_rail_open_the_page_and_the_theme_switches_live()
    {
        var w = Open("--settings");
        Assert.True(w.SettingsShowing);
        Assert.True(w.GetLogicalDescendants().OfType<RailItem>().Single(r => r.Key == "settings").IsSelected);
        var page = (SettingsPage)w.FindControl<ScrollViewer>("MainScroll")!.Content!;
        page.GetLogicalDescendants().OfType<RadioButton>().Single(r => (string?)r.Tag == "dark").IsChecked = true;
        Assert.Equal(ThemeVariant.Dark, Application.Current!.RequestedThemeVariant);
        Assert.Equal("dark", new SettingsFile(t["settings.txt"]).Read("theme", ""));

        w.GetLogicalDescendants().OfType<RailItem>().Single(r => r.Key == "recent").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.False(w.SettingsShowing);
        w.GetLogicalDescendants().OfType<RailItem>().Single(r => r.Key == "settings").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.True(w.SettingsShowing);
        w.Close();
    }
}
