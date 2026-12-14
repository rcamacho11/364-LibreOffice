using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using LOHome.Core;

namespace LOHome.Platform;

/// <summary>
/// Everything that differs between Windows, macOS and Linux sits behind this interface,
/// so the UI code has no "if Windows" branches. One implementation per OS: WindowsPlatform.cs, MacPlatform.cs, LinuxPlatform.cs.
/// Dark mode needs nothing here: Avalonia follows the system theme on all three.
/// </summary>
public interface IPlatform
{
    /// <summary>"Windows", "macOS" or "Linux", as shown in "Follow Windows" and "Windows language settings".</summary>
    string Name { get; }

    /// <summary>The UI font, as an Avalonia font family (a comma-separated fallback list is allowed).</summary>
    string UiFont { get; }

    /// <summary>Where pins, the file cache and settings.txt live.</summary>
    string DataDir { get; }

    /// <summary>True when our content is drawn into the title bar (macOS), so the window needs a title strip.</summary>
    bool DrawsTitleBar { get; }

    /// <summary>Label for the Ctrl key in hints ("Ctrl" or "⌘").</summary>
    string CtrlLabel { get; }

    /// <summary>Label for the Alt key in hints ("Alt" or "⌥").</summary>
    string AltLabel { get; }

    /// <summary>LibreOffice's user profile folder (the one holding user/registrymodifications.xcu).</summary>
    string ProfileDir { get; }

    /// <summary>Where soffice is installed, or null if LibreOffice can't be found.</summary>
    string? FindSoffice();

    /// <summary>Where the Recent and My files lists come from on this OS.</summary>
    FileSources FileSources(string? demoRoot);

    /// <summary>True on macOS, where shortcuts use ⌘ (Meta) instead of Ctrl.</summary>
    bool UsesCommandKey { get; }

    /// <summary>Opens a file in its default app (PDFs: the system's PDF viewer).</summary>
    void OpenWithDefaultApp(string path);

    // ---- file actions (milestone 5) ----

    /// <summary>True when deleted files go to a "Recycle Bin" (Windows), false for a "Trash" (macOS, Linux).</summary>
    bool HasRecycleBin { get; }

    /// <summary>Moves a file to the Recycle Bin or Trash. Throws IOException with a readable message on failure.</summary>
    void MoveToTrash(string path);

    /// <summary>Opens the file's folder with the file selected (Explorer, Finder; on Linux the file manager).</summary>
    void ShowInFolder(string path);

    /// <summary>Opens a folder in the file manager.</summary>
    void OpenFolder(string dir);

    /// <summary>False where there is no share sheet we can show; the menu then leaves Share out.</summary>
    bool CanShare { get; }

    /// <summary>Shows the system share sheet. Returns false if it couldn't.</summary>
    bool Share(string path);

    /// <summary>False where there is no properties window; the menu then leaves Properties out.</summary>
    bool CanShowProperties { get; }

    /// <summary>Shows the system's properties window (Windows) or Get Info (macOS). Returns false if it couldn't.</summary>
    bool ShowProperties(string path);

    // ---- settings page (milestone 6) ----

    /// <summary>Opens the system's language settings; false where there is none to open (the button is then hidden).</summary>
    bool CanOpenLanguageSettings { get; }
    void OpenLanguageSettings();

    /// <summary>LibreOffice's version ("25.8.3.2"), or null. May be slow (Linux runs soffice --version): call it off the UI thread.</summary>
    string? LibreOfficeVersion(string? soffice);

    /// <summary>True on Windows, where setup installs the automatic updater (winget, logged to update.log).</summary>
    bool HasUpdater { get; }

    /// <summary>The updater's log, for the "Last check" line; null where there is none.</summary>
    string? UpdateLog { get; }

    /// <summary>Checks for and installs a LibreOffice update now (Windows: winget). Returns an English message for Lang.T.</summary>
    string CheckForUpdatesNow();

    /// <summary>True while any LibreOffice window is open (soffice.bin, or soffice on macOS).</summary>
    bool LibreOfficeRunning();

    // ---- updates of 364 LibreOffice itself (Core/AppUpdate.cs) ----

    /// <summary>The release's update script in scripts/: "update.ps1" on Windows, "update.sh" elsewhere.</summary>
    string UpdateScript { get; }

    /// <summary>Unpacks a ZIP into a folder, keeping what the release needs (macOS: the app bundle; Linux: the executable bit).</summary>
    void Unzip(string zip, string dest);

    /// <summary>
    /// Starts &lt;releaseRoot&gt;/scripts/&lt;UpdateScript&gt; on its own: it waits for this app to quit, runs setup unattended,
    /// writes "ok &lt;version&gt;" or "failed &lt;version&gt;" to resultFile (and the setup output next to it as update.log),
    /// and with relaunch opens the app again. Older apps start newer scripts, so keep these arguments working.
    /// </summary>
    void StartUpdate(string releaseRoot, string resultFile, bool relaunch);
}

public static class Os
{
    public static IPlatform Current { get; set; } = null!;

    public static IPlatform Detect() =>
        OperatingSystem.IsWindows() ? new WindowsPlatform()
        : OperatingSystem.IsMacOS() ? new MacPlatform()
        : new LinuxPlatform();

    /// <summary>
    /// The bundled UI font for macOS and Linux: Selawik (Microsoft's open-source stand-in for Segoe UI)
    /// with Segoe's line spacing, renamed as its license requires. Built by app/tools/make-ui-font.py.
    /// </summary>
    internal const string BundledFont = "avares://364LibreOffice/Assets/Fonts#LOHomeSans";

    internal static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>The folders scanned for My files: Documents, Desktop, Downloads and OneDrive, those that exist.</summary>
    internal static string[] ScanRoots() =>
        new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Path.Combine(Home, "Downloads"),
            Path.Combine(Home, "OneDrive"),
        }
        .Where(d => d.Length > 0 && Directory.Exists(d)).Distinct(Paths.Comparer).ToArray();

    /// <summary>Sources shared by every OS: the roots (or the demo folder) and LibreOffice's profile.</summary>
    internal static FileSources Sources(IPlatform p, string? demoRoot,
        Func<IEnumerable<(string, DateTime)>>? osRecent = null, WatchSpec? osRecentWatch = null)
    {
        if (!string.IsNullOrEmpty(demoRoot)) return new FileSources { Roots = [demoRoot], Demo = true };
        var userDir = Path.Combine(p.ProfileDir, "user");
        var watches = new List<WatchSpec> { new(userDir, "registrymodifications.xcu", false) };
        if (osRecentWatch is { } w) watches.Add(w);
        return new FileSources
        {
            Roots = ScanRoots(),
            Profile = LoProfile.InProfileDir(p.ProfileDir),
            OsRecent = osRecent,
            Watches = watches,
        };
    }

    /// <summary>A shortcut as the WPF app writes it ("Alt+Q", "Ctrl+N"), in this OS's words ("⌥Q", "⌘N" on macOS).</summary>
    public static string KeyHint(string winShortcut) =>
        Current.UsesCommandKey ? winShortcut.Replace("Ctrl+", Current.CtrlLabel).Replace("Alt+", Current.AltLabel).Replace("Shift+", "⇧") : winShortcut;

    /// <summary>Starts a program with arguments (no shell, so paths with spaces need no quoting).</summary>
    internal static void Run(string exe, params string[] args)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        System.Diagnostics.Process.Start(psi)?.Dispose();
    }

    /// <summary>Runs a program and waits for it; returns its exit code and output (stdout then stderr), or -1 if it can't start.</summary>
    internal static (int Code, string Output) RunAndWait(string exe, TimeSpan timeout, params string[] args)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo(exe)
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var p = System.Diagnostics.Process.Start(psi);
            if (p == null) return (-1, "");
            var err = p.StandardError.ReadToEndAsync();
            var o = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(timeout)) { try { p.Kill(true); } catch (InvalidOperationException) { } return (-1, ""); }
            return (p.ExitCode, o.Result + err.Result);
        }
        catch (System.ComponentModel.Win32Exception) { return (-1, ""); }
    }

    /// <summary>True if a process with one of these names is running.</summary>
    internal static bool AnyProcess(params string[] names) =>
        names.Any(n => { var ps = System.Diagnostics.Process.GetProcessesByName(n); foreach (var p in ps) p.Dispose(); return ps.Length > 0; });

    /// <summary>The bash update script (macOS, Linux): --wait-pid, --result and --relaunch.</summary>
    internal static void StartUpdateSh(string releaseRoot, string resultFile, bool relaunch)
    {
        var args = new List<string> { Path.Combine(releaseRoot, "scripts", "update.sh"),
            "--wait-pid", Environment.ProcessId.ToString(), "--result", resultFile };
        if (relaunch) args.Add("--relaunch");
        Run("/bin/bash", [.. args]);
    }

    /// <summary>The first of these paths that exists, or null.</summary>
    internal static string? FirstExisting(params string[] paths) => paths.FirstOrDefault(File.Exists);
}

