using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using LOHome.Core;
using LOHome.Platform;

namespace LOHome.Views;

/// <summary>What the settings page needs from the window.</summary>
public sealed class SettingsContext
{
    public required IPlatform Platform { get; init; }
    public string? Soffice { get; init; }
    public required LoProfile Profile { get; init; }
    public required SettingsFile Settings { get; init; }
    /// <summary>Starts LibreOffice with one argument: ".uno:OptionsTreeDialog", ".uno:ExtensionManager", or "" for the start screen.</summary>
    public required Action<string> Launch { get; init; }
    /// <summary>The theme was changed to "system", "light" or "dark".</summary>
    public required Action<string> ThemeChanged { get; init; }
    /// <summary>Where "Open Office Files" points: Documents/Office Files, the folder the macros save into.</summary>
    public string OfficeFiles { get; init; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Office Files");
    /// <summary>Updates of 364 LibreOffice itself; null where there are none (tests, demo mode).</summary>
    public Updater? Updater { get; init; }
    /// <summary>The window's Update now (download, install, open again).</summary>
    public Action? UpdateNow { get; init; }
}

/// <summary>
/// The settings page: Appearance, Language, AutoSave, LibreOffice, Where your files are saved, Updates and
/// Keyboard shortcuts (WPF: BuildSettings). Text that names Windows names macOS or "the system" elsewhere.
/// </summary>
public partial class SettingsPage : UserControl
{
    readonly SettingsContext ctx;
    readonly IPlatform os;

    /// <summary>The "Last check" line (Windows), or the version line while it loads; for tests.</summary>
    public TextBlock? UpdateStatus { get; private set; }
    public TextBlock VersionLine { get; } = new() { Classes = { "strong" } };
    public Button? CheckButton { get; private set; }
    /// <summary>The version lookup (slow on Linux) and any update check; tests await it.</summary>
    public Task Pending { get; private set; } = Task.CompletedTask;

    public SettingsPage() : this(new SettingsContext
    {
        Platform = Os.Current ?? Os.Detect(), Profile = new LoProfile(""), Settings = new SettingsFile(""), Launch = _ => { }, ThemeChanged = _ => { },
    }) { }   // for the XAML previewer

    public SettingsPage(SettingsContext ctx)
    {
        this.ctx = ctx;
        os = ctx.Platform;
        InitializeComponent();
        Title.Text = Lang.T("Settings");
        // Section glyphs are the WPF ones' Fluent counterparts (app/tools/subset-icons.py).
        Root.Children.Add(Section("Appearance", Icons.Theme, AppearanceRows()));
        Root.Children.Add(Section("Language", Icons.Language, LanguageRows()));
        Root.Children.Add(Section("AutoSave", Icons.Save, AutoSaveRows()));
        Root.Children.Add(Section("LibreOffice", Icons.Document, LibreOfficeRows()));
        Root.Children.Add(Section("Where your files are saved", Icons.Folder, FolderRows()));
        Root.Children.Add(Section("Updates", Icons.Sync, UpdateRows().Concat(AppUpdateRows())));
        Root.Children.Add(Section("Keyboard shortcuts (same as Microsoft Office)", Icons.Keyboard, ShortcutRows()));
        Root.Children.Add(new TextBlock { Text = AppInfo.Name + " " + AppInfo.Version, Classes = { "fg2" }, FontSize = 12, Margin = new Thickness(2, 6, 0, 0) });
    }

    // ---------------- pieces (WPF: Section, Btn, Buttons, Note, Strong) ----------------

    static Border Section(string title, string glyph, IEnumerable<Control> rows)
    {
        var sp = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var icon = FileRows.Glyph(glyph, 18, null, "fg");
        icon.Margin = new Thickness(0, 0, 10, 0);
        head.Children.Add(icon);
        head.Children.Add(new TextBlock { Text = Lang.T(title), FontSize = 16, FontWeight = FontWeight.SemiBold, Classes = { "fg" } });
        sp.Children.Add(head);
        foreach (var r in rows) sp.Children.Add(r);
        return new Border { Child = sp, Classes = { "section" }, Tag = title };
    }

    static TextBlock Note(string text) => new() { Text = text, Classes = { "note" } };
    static TextBlock Strong(string text) => new() { Text = text, Classes = { "strong" } };

    static Button Btn(string text, Action click, bool primary)
    {
        var b = Dialog.Btn(text, primary);
        b.Click += (_, _) => click();
        return b;
    }

    static WrapPanel Buttons(params Button[] bs)
    {
        var w = new WrapPanel();
        foreach (var b in bs) w.Children.Add(b);
        return w;
    }

    /// <summary>"Windows", "macOS", or "the system" on Linux, whose desktops differ.</summary>
    string Follow(string windows, string mac, string other) => os.Name switch { "Windows" => windows, "macOS" => mac, _ => other };

    // ---------------- sections ----------------

    IEnumerable<Control> AppearanceRows()
    {
        yield return Note(Lang.T("Choose how this home screen looks."));
        var row = new WrapPanel();
        var current = ctx.Settings.Read("theme", "system");
        foreach (var (key, label) in new[] { ("system", Follow("Follow Windows", "Follow macOS", "Follow the system")), ("light", "Light"), ("dark", "Dark") })
        {
            var rb = new RadioButton { Content = Lang.T(label), GroupName = "theme", IsChecked = current == key, Classes = { "theme" }, Tag = key };
            rb.IsCheckedChanged += (_, _) =>
            {
                if (rb.IsChecked != true || ctx.Settings.Read("theme", "system") == key) return;
                ctx.Settings.Write("theme", key);
                ctx.ThemeChanged(key);
            };
            row.Children.Add(rb);
        }
        yield return row;
    }

    IEnumerable<Control> LanguageRows()
    {
        bool followsSystem = ctx.Profile.UiLocale().Length == 0;
        string shown = Lang.Code == "es" ? (Lang.Culture.Name.StartsWith("es") ? Lang.Culture.Name : "es-MX") : "en-US";
        var installed = string.Join(", ", LibreOffice.InstalledLangs(ctx.Soffice).Select(Lang.Name).Distinct().Order());
        yield return Note(Lang.T("This screen always uses the same language as LibreOffice."));
        yield return Strong(Lang.T("Current language: ") + Lang.Name(shown)
            + Lang.T(followsSystem ? Follow(" (follows Windows)", " (follows macOS)", " (follows the system)") : " (chosen in LibreOffice)"));
        yield return Note(Lang.T("Installed languages: ") + installed);
        yield return Note(Lang.T(Follow(
            "To change it, change the Windows display language, or pick a language in LibreOffice settings under Language Settings › Languages.",
            "To change it, change the macOS language, or pick a language in LibreOffice settings under Language Settings › Languages.",
            "To change it, change your system's language, or pick a language in LibreOffice settings under Language Settings › Languages.")));
        var choose = Btn(Lang.T("Choose in LibreOffice"), () => ctx.Launch(".uno:OptionsTreeDialog"), !os.CanOpenLanguageSettings);
        yield return os.CanOpenLanguageSettings
            ? Buttons(Btn(Lang.T(Follow("Windows language settings", "macOS language settings", "")), os.OpenLanguageSettings, true), choose)
            : Buttons(choose);
    }

    IEnumerable<Control> AutoSaveRows()
    {
        bool on = ctx.Profile.AutoSaveOn(out var mins);
        yield return Strong(on
            ? string.Format(Lang.T("AutoSave is on. Your open files are saved automatically {0}, in all LibreOffice apps."),
                mins == 1 ? Lang.T("every minute") : string.Format(Lang.T("every {0} minutes"), mins))
            : Lang.T("AutoSave is off. Turn it on in LibreOffice settings › Load/Save › General."));
        yield return Note(Lang.T("A new file is saved automatically after you save it once and give it a name."));
    }

    IEnumerable<Control> LibreOfficeRows()
    {
        yield return Note(Lang.T("Change spelling, your name and everything else inside LibreOffice."));
        yield return Buttons(
            Btn(Lang.T("Open LibreOffice settings"), () => ctx.Launch(".uno:OptionsTreeDialog"), true),
            Btn(Lang.T("Add-ons (extensions)"), () => ctx.Launch(".uno:ExtensionManager"), false),
            Btn(Lang.T("Classic start screen"), () => ctx.Launch(""), false));
    }

    IEnumerable<Control> FolderRows()
    {
        yield return Note(Lang.T("New files are saved here automatically:  Documents » Office Files"));
        yield return Buttons(
            Btn(Lang.T("Documents"), () => OpenFolder("Documents"), false),
            Btn(Lang.T("Workbooks"), () => OpenFolder("Workbooks"), false),
            Btn(Lang.T("Presentations"), () => OpenFolder("Presentations"), false),
            Btn(Lang.T("Drawings"), () => OpenFolder("Drawings"), false),
            Btn(Lang.T("Open Office Files"), () => OpenFolder(""), true));
    }

    /// <summary>Opens Office Files or one of its folders, making it first if needed (WPF: OpenFolder).</summary>
    public void OpenFolder(string sub)
    {
        var p = sub.Length == 0 ? ctx.OfficeFiles : Path.Combine(ctx.OfficeFiles, sub);
        try { Directory.CreateDirectory(p); os.OpenFolder(p); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { }
    }

    IEnumerable<Control> UpdateRows()
    {
        VersionLine.Text = Lang.T("LibreOffice version ") + "…";
        yield return VersionLine;
        // soffice --version (Linux) takes a moment: fill the version in when it's known.
        Pending = Task.Run(() => os.LibreOfficeVersion(ctx.Soffice)).ContinueWith(t =>
            Dispatcher.UIThread.Post(() => VersionLine.Text = Lang.T("LibreOffice version ") + (t.Result ?? "?")), TaskScheduler.Default);

        if (!os.HasUpdater)
        {
            yield return Note(Lang.T(os.Name == "macOS"
                ? "LibreOffice checks for updates by itself and tells you when a new version is ready."
                : "LibreOffice is updated with the rest of your system, through your system's software updates."));
            yield break;
        }
        yield return Note(Lang.T("Automatic updates are on. Windows checks every day and shortly after you start the computer, and installs new versions by itself while LibreOffice is closed. You don't need to do anything."));
        UpdateStatus = new TextBlock { Classes = { "strong" }, Margin = new Thickness(0, 0, 0, 10), Text = UpdateLog.Status(os.UpdateLog) };
        yield return UpdateStatus;
        CheckButton = Btn(Lang.T("Check for updates now"), CheckNow, true);
        yield return Buttons(CheckButton);
    }

    /// <summary>WPF: CheckNow. Refuses while LibreOffice is open (the installer can't replace it then).</summary>
    void CheckNow()
    {
        if (UpdateStatus == null || CheckButton == null) return;
        if (os.LibreOfficeRunning())
        {
            UpdateStatus.Text = Lang.T("Please close all LibreOffice windows first, then click \"Check for updates now\" again.");
            return;
        }
        CheckButton.IsEnabled = false;
        UpdateStatus.Text = Lang.T("Checking for updates... (if an update is found, Windows may ask for permission - click Yes)");
        Pending = Task.Run(os.CheckForUpdatesNow).ContinueWith(t => Dispatcher.UIThread.Post(() =>
        {
            UpdateStatus.Text = Lang.T(t.IsCompletedSuccessfully ? t.Result : "Could not check for updates right now. It will be tried again automatically.");
            CheckButton.IsEnabled = true;
        }), TaskScheduler.Default);
    }

    /// <summary>The "364 LibreOffice x.y.z" line and the update status, for tests.</summary>
    public TextBlock? AppUpdateStatus { get; private set; }
    public Button? AppCheckButton { get; private set; }
    public CheckBox? AutoUpdateBox { get; private set; }
    WrapPanel? appButtons;

    /// <summary>Updates of 364 LibreOffice itself, from GitHub (Core/AppUpdate.cs).</summary>
    IEnumerable<Control> AppUpdateRows()
    {
        var head = Strong(AppInfo.Name + " " + AppUpdate.Current);
        head.Margin = new Thickness(0, 14, 0, 4);
        yield return head;
        var u = ctx.Updater;
        if (u == null)
        {
            yield return Note(Lang.T("364 LibreOffice checks GitHub for a new version once a day."));
            yield break;
        }
        AppUpdateStatus = new TextBlock { Classes = { "note" } };
        yield return AppUpdateStatus;
        AutoUpdateBox = new CheckBox
        {
            Content = Lang.T("Install new versions by themselves when I close 364 LibreOffice"), IsChecked = u.Automatic,
            Classes = { "fg" }, Margin = new Thickness(0, 0, 0, 8),
        };
        AutoUpdateBox.IsCheckedChanged += (_, _) =>
        {
            u.Automatic = AutoUpdateBox.IsChecked == true;
            if (u.Automatic && u.Available != null && !u.FailedBefore) _ = u.Prepare();
        };
        yield return AutoUpdateBox;
        appButtons = new WrapPanel();
        yield return appButtons;
        u.Changed += OnAppUpdateChanged;
        DetachedFromVisualTree += (_, _) => u.Changed -= OnAppUpdateChanged;
        RenderAppUpdate();
    }

    void OnAppUpdateChanged() => Dispatcher.UIThread.Post(RenderAppUpdate);

    void RenderAppUpdate()
    {
        var u = ctx.Updater;
        if (u == null || AppUpdateStatus == null || appButtons == null) return;
        string msg = u.Busy && u.Available == null ? "Checking for updates..."
            : u.Available != null ? string.Format(Lang.T(u.FailedBefore ? "Version {0} is available, but the last try to install it didn't work." : "Version {0} is available."), u.Available.Version)
            : u.Status == "offline" ? "Couldn't reach GitHub. It will be tried again later."
            : "You have the latest version.";
        AppUpdateStatus.Text = DateTime.TryParseExact(u.LastCheck, "s", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var last)
            ? UpdateLog.Status($"{last:yyyy-MM-dd HH:mm}  {msg}", Format.Friendly)
            : Lang.T(msg);
        appButtons.Children.Clear();
        if (u.Available != null)
        {
            var now = Btn(Lang.T("Update now"), () => ctx.UpdateNow?.Invoke(), true);
            appButtons.Children.Add(now);
        }
        AppCheckButton = Btn(Lang.T("Check for 364 LibreOffice updates"), () => { Pending = u.Check(manual: true); RenderAppUpdate(); }, u.Available == null);
        AppCheckButton.IsEnabled = !u.Busy;
        appButtons.Children.Add(AppCheckButton);
    }

    IEnumerable<Control> ShortcutRows()
    {
        bool es = Lang.Code == "es";
        // Spanish LibreOffice (like Spanish Office) uses its own letters for New, Open, Save, Bold and Find.
        var keys = new (string Keys, string What)[]
        {
            ("Alt+Q", "Search for any command"),
            (es ? "Ctrl+U / Ctrl+A / Ctrl+G" : "Ctrl+N / Ctrl+O / Ctrl+S", "New / Open / Save"), ("F12", "Save As"),
            (es ? "Ctrl+N / Ctrl+K / Ctrl+S" : "Ctrl+B / Ctrl+I / Ctrl+U", "Bold / Italic / Underline"),
            (es ? "Ctrl+B" : "Ctrl+F", "Find"),
            ("Ctrl+D", "Font settings (Writer)  ·  Duplicate slide (Impress)"), ("Ctrl+Shift+> / <", "Bigger / smaller text"),
            ("Ctrl+Alt+1, 2, 3", "Heading 1, 2, 3 (Writer)"), ("Ctrl+Space", "Clear formatting (Writer)"),
            (es ? "Ctrl+T" : "Ctrl+E", "Center text"),
            ("Ctrl+Alt+M", "Add a comment"), ("Ctrl+Shift+E", "Track changes (Writer)"),
            ("Alt+=", "AutoSum (Calc)"), ("Ctrl+R / Ctrl+D", "Fill right / down (Calc)"), ("F4", "Make reference absolute (Calc)"),
            ("Ctrl+M", "New slide (Impress)"), ("F5 / Shift+F5", "Start slideshow / from current slide"),
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("190,*"), Name = "Shortcuts" };
        for (int i = 0; i < keys.Length; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var k = new TextBlock { Text = Os.KeyHint(keys[i].Keys), FontSize = 13, FontWeight = FontWeight.SemiBold, Classes = { "fg" }, Margin = new Thickness(0, 3) };
            var d = new TextBlock { Text = Lang.T(keys[i].What), FontSize = 13, Classes = { "fg2" }, Margin = new Thickness(0, 3) };
            Grid.SetRow(k, i); Grid.SetRow(d, i); Grid.SetColumn(d, 1);
            grid.Children.Add(k); grid.Children.Add(d);
        }
        yield return grid;
    }
}
