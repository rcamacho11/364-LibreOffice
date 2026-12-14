using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LOHome.Core;
using LOHome.Platform;

namespace LOHome.Views;

/// <summary>What the window works with. The app uses <see cref="ForThisComputer"/>; UI tests pass their own.</summary>
public sealed class WindowDeps
{
    public required Pins Pins { get; init; }
    /// <summary>Where the lists come from; null means this OS's real sources (or LOHOME_DEMO_ROOT).</summary>
    public FileSources? Sources { get; init; }
    public string[] Args { get; init; } = [];
    public string? CacheFile { get; init; }
    public IPlatform Platform { get; init; } = Os.Current;
    public string? Soffice { get; init; }
    /// <summary>Starts LibreOffice with one argument ("" for none). Null: run <see cref="Soffice"/>.</summary>
    public Action<string>? Start { get; init; }
    /// <summary>Null: the themed dialogs. Tests answer them instead.</summary>
    public Func<Window, IDialogs>? Dialogs { get; init; }
    /// <summary>Where the private LibreOffice profile for PDF export lives (the data folder).</summary>
    public string DataDir { get; init; } = AppData.Dir;
    /// <summary>LibreOffice's profile, for the settings page (AutoSave). Null: this OS's.</summary>
    public LoProfile? Profile { get; init; }
    /// <summary>settings.txt (theme). Null: the data folder's.</summary>
    public SettingsFile? Settings { get; init; }
    /// <summary>Updates of 364 LibreOffice from GitHub; null: none (tests, demo mode).</summary>
    public Updater? Updater { get; init; }

    public static WindowDeps ForThisComputer(string[] args) => new()
    {
        Pins = new Pins(AppData.PinFile).Load(),
        Args = args,
        Soffice = Os.Current.FindSoffice(),
        Updater = App.Updater,
    };
}

public partial class MainWindow : Window, IFileActions
{
    readonly List<RailItem> rail;
    readonly WindowDeps deps;
    readonly Pins pins;
    readonly FileIndex index;
    readonly IPlatform os;
    readonly IDialogs dialogs;
    readonly HomePage home = new();
    readonly DispatcherTimer toastTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    readonly string langAtStart = Lang.Code;

    /// <summary>The kind shown when a category page is open, else null.</summary>
    public DocKind? CurrentKind => Category.IsVisible ? Category.Kind : null;

    /// <summary>The file menu now open (for tests and the LOHOME_TEST_MENU hook), else null.</summary>
    public ContextMenu? OpenMenu { get; private set; }

    /// <summary>The toast's text while it shows, else null.</summary>
    public string? ToastText => ToastBox.IsVisible ? ToastLabel.Text : null;

    /// <summary>Settle when a background file action (PDF export, Properties) is done; tests await it.</summary>
    public Task Pending { get; private set; } = Task.CompletedTask;

    public MainWindow() : this(WindowDeps.ForThisComputer(Environment.GetCommandLineArgs())) { }

    public MainWindow(WindowDeps deps)
    {
        this.deps = deps;
        pins = deps.Pins;
        os = deps.Platform;
        InitializeComponent();
        dialogs = deps.Dialogs?.Invoke(this) ?? new WindowDialogs(this);
        FontFamily = new FontFamily(os.UiFont);

        if (os.DrawsTitleBar)
        {
            ExtendClientAreaToDecorationsHint = true;
            ExtendClientAreaTitleBarHeightHint = 30;
            TitleStrip.IsVisible = true;
            Height += 30; MinHeight += 30;   // the strip is inside our window; on Windows the title bar is outside it
        }

        rail = RailTop.Children.Concat(RailBottom.Children).OfType<RailItem>().ToList();
        var labels = new Dictionary<string, string>
        {
            ["recent"] = Lang.T("Home"), ["create"] = Lang.T("Create"), ["mine"] = Lang.T("My files"),
            ["open"] = Lang.T("Open"), ["settings"] = Lang.T("Settings"),
        };
        var tints = new Dictionary<string, Color>
        {
            ["writer"] = AppInfo.WordBlue, ["calc"] = AppInfo.SheetGreen,
            ["impress"] = AppInfo.SlideOrange, ["draw"] = AppInfo.DrawPurple,
        };
        foreach (var item in rail)
        {
            if (labels.TryGetValue(item.Key, out var label)) item.Label = label;
            if (tints.TryGetValue(item.Key, out var tint)) item.Tint = new SolidColorBrush(tint);
            item.Click += OnRailClick;
        }

        // The lists: shown at once from the cache, then refreshed in the background and kept live by watchers.
        index = new FileIndex(deps.Sources ?? os.FileSources(AppData.DemoRoot), new FileCache(deps.CacheFile ?? AppData.CacheFile), pins);
        index.LoadCache();
        index.Changed += () => Dispatcher.UIThread.Post(RenderPage);
        home.Attach(index, this);
        Category.Attach(index, this);
        toastTimer.Tick += (_, _) => { ToastBox.IsVisible = false; toastTimer.Stop(); };

        var snapshot = Environment.GetEnvironmentVariable("LOHOME_TEST_SNAPSHOT");
        if (!string.IsNullOrEmpty(snapshot)) index.RefreshNow();   // the picture shows the real files, not an empty cache

        ShowStartPage(deps.Args);

        Opened += (_, _) => { index.StartWatching(); index.RequestRefresh(); RunTestHooks(snapshot); };
        Activated += (_, _) => OnActivated();
        Closed += (_, _) => { index.Dispose(); toastTimer.Stop(); if (deps.Updater != null) deps.Updater.Changed -= OnUpdateChanged; };
        if (deps.Updater != null)
        {
            deps.Updater.Changed += OnUpdateChanged;
            RenderUpdateBar();
        }
        _ = new Shortcuts(this,
            search: () => { ShowHome("recent"); home.FocusSearch(); },
            newFile: () => Launch((CurrentKind ?? DocKind.Writer).Arg),   // WPF: the category page's kind, else Writer
            open: OpenDialog);
    }

    // ---------------- test hooks ----------------

    /// <summary>
    /// LOHOME_TEST_MENU=1 opens the first file's menu; LOHOME_TEST_DIALOG=delete|alert shows a dialog (and changes nothing).
    /// LOHOME_TEST_SNAPSHOT=&lt;file.png&gt; then draws the window (or the dialog) into a PNG and quits:
    /// the same pixels on every OS, with no screen-recording permission needed.
    /// </summary>
    void RunTestHooks(string? snapshot)
    {
        var testDialog = Environment.GetEnvironmentVariable("LOHOME_TEST_DIALOG");
        bool testMenu = Environment.GetEnvironmentVariable("LOHOME_TEST_MENU") == "1";
        if (string.IsNullOrEmpty(snapshot) && testDialog == null && !testMenu) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (testDialog == "delete")
                _ = dialogs.Confirm(Lang.T("Delete this file?"), string.Format(Lang.T(TrashQuestion), "Untitled 1.docx"), Lang.T("Delete"), true);
            else if (testDialog == "alert")
                _ = dialogs.Alert(Lang.T("This file is open in LibreOffice. Close it first, then try again."));
            if (testMenu) OpenFirstFileMenu();
            if (string.IsNullOrEmpty(snapshot)) return;
            if (testDialog is "delete" or "alert") WhenDialogShows(w => SaveSnapshot(w, snapshot));
            else Dispatcher.UIThread.Post(() => SaveSnapshot(this, snapshot), DispatcherPriority.ApplicationIdle);
        }, DispatcherPriority.ApplicationIdle);
    }

    void OpenFirstFileMenu()
    {
        var host = Category.IsVisible ? Category.FindControl<StackPanel>("ListHost") : home.FindControl<StackPanel>("ListHost");
        if (host?.Children.OfType<Border>().FirstOrDefault() is not { Child: Grid g } row) return;
        ShowFileMenu(DocOf(row), g.Children.OfType<Border>().Last(), false);
    }

    static Doc DocOf(Control row) => (Doc)row.Tag!;

    static void WhenDialogShows(Action<Window> then)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        timer.Tick += (_, _) =>
        {
            if (Dialog.Last is not { IsVisible: true } w) return;
            timer.Stop();
            Dispatcher.UIThread.Post(() => then(w), DispatcherPriority.ApplicationIdle);
        };
        timer.Start();
    }

    void SaveSnapshot(Window w, string path)
    {
        var size = new PixelSize((int)w.Bounds.Width, (int)w.Bounds.Height);
        using (var bmp = new RenderTargetBitmap(size, new Vector(96, 96)))
        {
            bmp.Render(w);
            bmp.Save(path, PngBitmapEncoderOptions.Default);
        }
        if (w != this) w.Close();
        Close();
    }

    // ---------------- pages ----------------

    /// <summary>The page shown at start, from --show= or --settings (the WPF app's test hooks).</summary>
    void ShowStartPage(string[] args)
    {
        var show = args.Where(a => a.StartsWith("--show=", StringComparison.OrdinalIgnoreCase))
                       .Select(a => a[7..].ToLowerInvariant()).FirstOrDefault();
        if (args.Any(a => a.Equals("--settings", StringComparison.OrdinalIgnoreCase)) || show == "settings") ShowSettings();
        else if (DocKind.ByKey(show ?? "") is { } kind) ShowCategory(kind);
        else ShowHome(show is "mine" or "pinned" ? show : "recent");
    }

    /// <summary>Redraws whichever list is showing (after a scan or a pin).</summary>
    void RenderPage()
    {
        if (Category.IsVisible) Category.Render();
        else if (MainScroll.Content == home) home.Render();
    }

    public void ShowHome(string view)
    {
        Category.IsVisible = false;
        MainScroll.IsVisible = true;
        MainScroll.Content = home;
        home.SetView(view);
        SelectRail(view == "mine" ? "mine" : "recent");
    }

    /// <summary>The Writer, Calc, Impress or Draw page (WPF: ShowCategory).</summary>
    public void ShowCategory(DocKind kind)
    {
        MainScroll.IsVisible = false;
        Category.IsVisible = true;
        Category.Show(kind);
        SelectRail(kind.Key);
    }

    /// <summary>The settings page, built fresh each time (WPF: ShowSettings), so it shows the current AutoSave and language.</summary>
    public void ShowSettings()
    {
        Category.IsVisible = false;
        MainScroll.IsVisible = true;
        MainScroll.Content = new SettingsPage(new SettingsContext
        {
            Platform = os,
            Soffice = deps.Soffice,
            Profile = deps.Profile ?? LoProfile.InProfileDir(os.ProfileDir),
            Settings = deps.Settings ?? new SettingsFile(AppData.SettingsPath),
            Launch = Launch,
            ThemeChanged = ApplyTheme,
            Updater = deps.Updater,
            UpdateNow = UpdateNow,
        });
        MainScroll.Offset = default;
        SelectRail("settings");
    }

    public bool SettingsShowing => MainScroll.IsVisible && MainScroll.Content is SettingsPage;

    /// <summary>"system", "light" or "dark": switches at once (the WPF app had to reopen its window).</summary>
    static void ApplyTheme(string key)
    {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = key switch { "dark" => ThemeVariant.Dark, "light" => ThemeVariant.Light, _ => ThemeVariant.Default };
    }

    void OnRailClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not RailItem item) return;
        switch (item.Key)
        {
            case "recent": ShowHome("recent"); break;
            case "create": ShowHome("recent"); MainScroll.ScrollToHome(); break;   // WPF: back to Home, scrolled to Create new
            case "mine": ShowHome("mine"); break;
            case "open": OpenDialog(); break;
            case "settings": ShowSettings(); break;
            default:
                if (DocKind.ByKey(item.Key) is { } kind) ShowCategory(kind);
                break;
        }
    }

    void SelectRail(string key)
    {
        foreach (var item in rail) item.IsSelected = item.Key == key;
    }

    /// <summary>
    /// WPF: on Activated, reload the lists; and if LibreOffice's language changed while we were away,
    /// reopen in the new language, on the same page.
    /// </summary>
    void OnActivated()
    {
        index.RequestRefresh();
        if (Environment.GetEnvironmentVariable("LOHOME_TEST_LANG") != null || deps.Sources != null) return;   // tests fix the language
        Lang.Init(LoProfile.InProfileDir(os.ProfileDir), deps.Soffice);
        if (Lang.Code == langAtStart) return;
        var w = new MainWindow(WindowDeps.ForThisComputer(SettingsShowing ? ["", "--settings"] : CurrentKind is { } k ? ["", "--show=" + k.Key] : []))
        {
            Position = Position, Width = Width, Height = Height, WindowStartupLocation = WindowStartupLocation.Manual, WindowState = WindowState,
        };
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.MainWindow = w;
        w.Show();
        Close();
    }

    // ---------------- toast ----------------

    /// <summary>A short message at the bottom for 4 seconds (WPF: Toast).</summary>
    public void Toast(string msg)
    {
        ToastLabel.Text = msg;
        ToastBox.IsVisible = true;
        toastTimer.Stop();
        toastTimer.Start();
    }

    // ---------------- update bar (Core/AppUpdate.cs) ----------------

    bool updateLater;

    void OnUpdateChanged() => Dispatcher.UIThread.Post(RenderUpdateBar);

    /// <summary>"364 LibreOffice 2.1.0 is available." with Update now, What's new and Later, while a newer release is known.</summary>
    public void RenderUpdateBar()
    {
        var u = deps.Updater;
        var r = u?.Available;
        UpdateBar.IsVisible = r != null && !updateLater;
        if (u == null || r == null) return;
        var text = string.Format(Lang.T("364 LibreOffice {0} is available."), r.Version);
        if (u.FailedBefore) text += " " + Lang.T("The last try to install it didn't work.");
        else if (u.Automatic && u.ReadyRoot != null) text += " " + Lang.T("It will be installed when you close 364 LibreOffice.");
        UpdateText.Text = text;

        UpdateButtons.Children.Clear();
        var now = Dialog.Btn(Lang.T("Update now"), true);
        now.IsEnabled = !u.Busy || u.ReadyRoot != null;
        now.Click += (_, _) => UpdateNow();
        var notes = Dialog.Btn(Lang.T("What's new"), false);
        notes.Click += (_, _) => os.OpenWithDefaultApp(r.PageUrl);
        var later = Dialog.Btn(Lang.T("Later"), false);
        later.Click += (_, _) => { updateLater = true; RenderUpdateBar(); };
        UpdateButtons.Children.Add(now);
        UpdateButtons.Children.Add(notes);
        UpdateButtons.Children.Add(later);
    }

    /// <summary>Downloads the update if needed, starts it (setup runs, then the app opens again) and quits.</summary>
    public async void UpdateNow()
    {
        var u = deps.Updater;
        if (u?.Available == null) return;
        if (os.LibreOfficeRunning()) { Toast(Lang.T("Close all LibreOffice windows first, then click Update now again.")); return; }
        UpdateText.Text = Lang.T("Downloading the update...");
        foreach (var b in UpdateButtons.Children.OfType<Button>()) b.IsEnabled = false;
        if (await u.Prepare() == null || !u.Install(relaunch: true))
        {
            RenderUpdateBar();
            Toast(Lang.T("The update couldn't be downloaded. Check your internet connection and try again."));
            return;
        }
        UpdateText.Text = Lang.T("Installing the update. 364 LibreOffice will open again in a moment.");
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.Shutdown();
        else Close();
    }

    // ---------------- actions ----------------

    public async void Launch(string arg)
    {
        try
        {
            if (deps.Start != null) deps.Start(arg);
            else if (arg.Length == 0) LibreOffice.Start(deps.Soffice);   // the classic start screen
            else LibreOffice.Start(deps.Soffice, arg);
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            await dialogs.Alert(Lang.T("Could not start LibreOffice:") + "\n" + ex.Message);
        }
    }

    public void OpenDoc(Doc d) => OpenPath(d.Path);

    async void OpenPath(string p)
    {
        if (!File.Exists(p)) { await dialogs.Alert(Lang.T("This file has been moved or deleted:") + "\n" + p); return; }
        if (p.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            try { os.OpenWithDefaultApp(p); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { await dialogs.Alert(ex.Message); }
            return;
        }
        Launch(p);
    }

    public async void OpenDialog()
    {
        static FilePickerFileType Type(string name, params string[] exts) => new(Lang.T(name)) { Patterns = exts.Select(x => "*" + x).ToArray() };
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Lang.T("Open"),
            AllowMultiple = true,
            FileTypeFilter =
            [
                Type("All documents", [.. DocKind.All.SelectMany(k => k.Exts)]),
                Type("Text documents", ".docx", ".doc", ".odt", ".rtf"),
                Type("Spreadsheets", DocKind.Calc.Exts),
                Type("Presentations", DocKind.Impress.Exts),
                Type("Drawings", DocKind.Draw.Exts),
                new(Lang.T("All files")) { Patterns = ["*"] },
            ],
        });
        foreach (var f in files)
            if (f.TryGetLocalPath() is { } p) OpenPath(p);
    }

    public void TogglePin(Doc d)
    {
        pins.Toggle(d.Path);
        index.PinsChanged();       // redraws at once
        index.RequestRefresh();    // a newly pinned file joins Recent
    }

    // ---------------- the file menu (WPF: FileMenu, Mi, Sep) ----------------

    static ControlTheme ThemeOf(string key) => (ControlTheme)Application.Current!.FindResource(key)!;

    MenuItem Mi(string glyph, string text, Action click, bool filled = false)
    {
        var icon = FileRows.Glyph(glyph, 15, null, filled ? ["fg", "filled"] : ["fg"]);
        icon.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        var m = new MenuItem { Header = text, Icon = icon, Theme = ThemeOf("FileMenuItem") };
        m.Click += (_, _) => click();
        return m;
    }

    Separator Sep() => new() { Theme = ThemeOf("FileMenuSeparator") };

    /// <summary>The menu's items, in the WPF order. Share and Properties only where the OS has them.</summary>
    public List<Control> FileMenuItems(Doc d)
    {
        bool mac = os.Name == "macOS";
        var items = new List<Control> { Mi(Icons.OpenFile, Lang.T("Open"), () => OpenDoc(d)) };
        if (os.CanShare) items.Add(Mi(Icons.Share, Lang.T("Share"), () => ShareFile(d)));
        items.Add(Sep());
        items.Add(Mi(Icons.Rename, Lang.T("Rename"), () => RenameFile(d)));
        items.Add(Mi(Icons.DocumentCopy, Lang.T("Make a copy"), () => CopyFile(d)));
        if (d.Ext != ".pdf") items.Add(Mi(Icons.Pdf, Lang.T("Save a copy as PDF"), () => ExportPdf(d)));
        items.Add(Mi(Icons.Delete, Lang.T("Delete"), () => DeleteFile(d)));
        items.Add(Sep());
        items.Add(d.Pinned ? Mi(Icons.Pinned, Lang.T("Unpin"), () => TogglePin(d), filled: true) : Mi(Icons.Pin, Lang.T("Pin to list"), () => TogglePin(d)));
        items.Add(Mi(Icons.FolderOpen, Lang.T(mac ? "Show in Finder" : "Open file location"), () => ShowInFolder(d)));
        items.Add(Mi(Icons.Copy, Lang.T("Copy path"), () => CopyPath(d)));
        if (os.CanShowProperties) items.Add(Mi(Icons.Info, Lang.T(mac ? "Get Info" : "Properties"), () => ShowProperties(d)));
        return items;
    }

    public void ShowFileMenu(Doc d, Control anchor, bool atPointer)
    {
        OpenMenu?.Close();
        var menu = new ContextMenu { Theme = ThemeOf("FileMenu"), ItemsSource = FileMenuItems(d) };
        if (atPointer) menu.Placement = PlacementMode.Pointer;
        else { menu.Placement = PlacementMode.BottomEdgeAlignedRight; menu.PlacementTarget = anchor; }
        // The row looks hovered while its menu is open (file-menu.png), even after the pointer moves into the menu.
        var row = anchor.Classes.Contains("row") ? anchor : anchor.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Classes.Contains("row"));
        row?.Classes.Add("menu-open");
        menu.Closed += (_, _) => { row?.Classes.Remove("menu-open"); if (OpenMenu == menu) OpenMenu = null; };
        OpenMenu = menu;
        menu.Open(anchor);
    }

    // ---------------- file actions (WPF: ShareFile, RenameFile, CopyFile, DeleteFile, ExportPdf) ----------------

    /// <summary>The delete question, worded for this OS's Recycle Bin or Trash.</summary>
    string TrashQuestion => os.HasRecycleBin
        ? "\"{0}\" will be moved to the Recycle Bin. You can restore it from there later."
        : "\"{0}\" will be moved to the Trash. You can restore it from there later.";

    string TrashDone => os.HasRecycleBin ? "Moved to the Recycle Bin:" : "Moved to the Trash:";

    /// <summary>A file was renamed, copied, deleted or exported: rescan now rather than wait for the watchers.</summary>
    void AfterFileChange() => index.RequestRefresh();

    async Task<bool> RefuseIfOpen(Doc d)
    {
        if (!LibreOffice.IsOpen(d.Path)) return false;
        await dialogs.Alert(Lang.T("This file is open in LibreOffice. Close it first, then try again."));
        return true;
    }

    void ShareFile(Doc d)
    {
        if (!File.Exists(d.Path)) { Toast(Lang.T("This file has been moved or deleted:") + " " + d.Name); return; }
        if (!os.Share(d.Path)) Toast(Lang.T("Sharing isn't available for this file."));
    }

    async void RenameFile(Doc d)
    {
        if (await RefuseIfOpen(d)) return;
        var name = await dialogs.Prompt(Lang.T("Rename"), Lang.T("New name:"), Path.GetFileNameWithoutExtension(d.Path), Lang.T("Rename"));
        if (name == null) return;
        switch (FileOps.CheckRename(d.Path, name, out var target))
        {
            case FileOps.RenameCheck.Unchanged: return;
            case FileOps.RenameCheck.BadName:
                await dialogs.Alert(Lang.T("A file name can't be empty or contain any of these characters:") + "  " + FileOps.InvalidList);
                return;
            case FileOps.RenameCheck.Exists:
                await dialogs.Alert(Lang.T("There's already a file with that name in this folder."));
                return;
        }
        try
        {
            FileOps.Rename(d.Path, target);
            pins.Rename(d.Path, target);
            Toast(Lang.T("Renamed to") + " " + Path.GetFileName(target));
            AfterFileChange();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await dialogs.Alert(Lang.T("Couldn't rename the file:") + "\n" + ex.Message);
        }
    }

    async void CopyFile(Doc d)
    {
        try
        {
            var target = FileOps.Copy(d.Path, Lang.T(" - Copy"));
            Toast(Lang.T("Copy created:") + " " + Path.GetFileName(target));
            AfterFileChange();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await dialogs.Alert(Lang.T("Couldn't copy the file:") + "\n" + ex.Message);
        }
    }

    async void DeleteFile(Doc d)
    {
        if (await RefuseIfOpen(d)) return;
        if (!await dialogs.Confirm(Lang.T("Delete this file?"), string.Format(Lang.T(TrashQuestion), d.Name), Lang.T("Delete"), true)) return;
        try
        {
            os.MoveToTrash(d.Path);
            pins.Remove(d.Path);
            Toast(Lang.T(TrashDone) + " " + d.Name);
            AfterFileChange();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            await dialogs.Alert(Lang.T("Couldn't delete the file:") + "\n" + ex.Message);
        }
    }

    async void ExportPdf(Doc d)
    {
        if (deps.Soffice == null) { await dialogs.Alert(Lang.T("Could not start LibreOffice:") + "\n" + "LibreOffice was not found."); return; }
        var pdf = FileOps.PdfPath(d.Path);
        if (File.Exists(pdf) && !await dialogs.Confirm(Lang.T("Replace the existing PDF?"),
                string.Format(Lang.T("\"{0}\" already exists. Replace it?"), Path.GetFileName(pdf)), Lang.T("Replace"), false)) return;
        Toast(Lang.T("Saving a PDF copy..."));
        var job = FileOps.ExportPdfAsync(deps.Soffice, d.Path, Path.Combine(deps.DataDir, "pdf-profile"));
        Pending = job;
        if (await job) { Toast(Lang.T("PDF saved:") + " " + Path.GetFileName(pdf)); AfterFileChange(); }
        else await dialogs.Alert(Lang.T("Couldn't create the PDF."));
    }

    async void ShowInFolder(Doc d)
    {
        try { os.ShowInFolder(d.Path); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            await dialogs.Alert(Lang.T("Couldn't open this:") + "\n" + d.Folder);
        }
    }

    async void CopyPath(Doc d)
    {
        if (Clipboard is { } cb) await cb.SetTextAsync(d.Path);
        Toast(Lang.T("Path copied."));
    }

    void ShowProperties(Doc d) => Pending = Task.Run(() => os.ShowProperties(d.Path));   // Finder's Get Info can take a moment
}
