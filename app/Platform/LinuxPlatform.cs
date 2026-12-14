using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LOHome.Core;

namespace LOHome.Platform;

public sealed class LinuxPlatform : IPlatform
{
    public string Name => "Linux";
    public string UiFont => Os.BundledFont;
    public string DataDir => Path.Combine(XdgDir("XDG_DATA_HOME", ".local", "share"), "364 LibreOffice");
    public bool DrawsTitleBar => false;
    public string CtrlLabel => "Ctrl";
    public string AltLabel => "Alt";

    static string XdgDir(string var, params string[] fallback)
    {
        var v = Environment.GetEnvironmentVariable(var);
        return string.IsNullOrEmpty(v) ? Path.Combine([Os.Home, .. fallback]) : v;
    }

    public string ProfileDir => Path.Combine(XdgDir("XDG_CONFIG_HOME", ".config"), "libreoffice", "4");

    static string? OnPath(string exe) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Select(dir => Path.Combine(dir, exe)).FirstOrDefault(File.Exists);

    public string? FindSoffice() =>
        OnPath("soffice") ?? Os.FirstExisting("/usr/lib/libreoffice/program/soffice", "/usr/lib64/libreoffice/program/soffice", "/opt/libreoffice/program/soffice");

    public FileSources FileSources(string? demoRoot)
    {
        var dataHome = XdgDir("XDG_DATA_HOME", ".local", "share");
        var xbel = Path.Combine(dataHome, "recently-used.xbel");
        return Os.Sources(this, demoRoot, () => OsRecent.Xbel(xbel), new WatchSpec(dataHome, "recently-used.xbel", false));
    }

    public bool UsesCommandKey => false;
    public void OpenWithDefaultApp(string path) => Os.Run("xdg-open", path);

    // ---------------- file actions ----------------

    public bool HasRecycleBin => false;

    /// <summary>gio trash (GNOME, and most desktops have glib), else KDE's kioclient, else trash-cli.</summary>
    public void MoveToTrash(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("The file was not found.", path);
        foreach (var (exe, args) in new (string, string[])[]
                 {
                     ("gio", ["trash", path]), ("kioclient6", ["move", path, "trash:/"]), ("kioclient5", ["move", path, "trash:/"]), ("trash-put", [path]),
                 })
        {
            if (OnPath(exe) is not { } full) continue;
            var (code, output) = Os.RunAndWait(full, TimeSpan.FromSeconds(30), args);
            if (code == 0 && !File.Exists(path)) return;
            throw new IOException(output.Trim().Length > 0 ? output.Trim() : "The file could not be moved to the Trash.");
        }
        throw new IOException("No Trash tool was found (gio, kioclient or trash-put).");
    }

    /// <summary>The freedesktop FileManager1 interface selects the file (Files, Dolphin, Nemo...); else open the folder.</summary>
    public void ShowInFolder(string path)
    {
        if (OnPath("dbus-send") is { } dbus)
        {
            var (code, _) = Os.RunAndWait(dbus, TimeSpan.FromSeconds(5), "--session", "--print-reply", "--dest=org.freedesktop.FileManager1",
                "--type=method_call", "/org/freedesktop/FileManager1", "org.freedesktop.FileManager1.ShowItems",
                "array:string:" + new Uri(path).AbsoluteUri, "string:");
            if (code == 0) return;
        }
        OpenFolder(Path.GetDirectoryName(path) ?? path);
    }

    public void OpenFolder(string dir) => Os.Run("xdg-open", dir);

    public bool CanShare => false;
    public bool Share(string path) => false;
    public bool CanShowProperties => false;
    public bool ShowProperties(string path) => false;

    // ---------------- settings ----------------

    // Each desktop has its own settings app; the page tells people to use LibreOffice's setting instead.
    public bool CanOpenLanguageSettings => false;
    public void OpenLanguageSettings() { }

    public string? LibreOfficeVersion(string? soffice)
    {
        if (soffice == null) return null;
        var (code, o) = Os.RunAndWait(soffice, TimeSpan.FromSeconds(20), "--version");
        return code == 0 ? VersionFromOutput(o) : null;
    }

    /// <summary>"LibreOffice 24.2.7.2 420(Build:2)" → "24.2.7.2".</summary>
    public static string? VersionFromOutput(string output)
    {
        var m = Regex.Match(output, @"LibreOffice\S*\s+(\d+(?:\.\d+)+)");
        return m.Success ? m.Groups[1].Value : null;
    }

    // Distributions update LibreOffice with the rest of the system.
    public bool HasUpdater => false;
    public string? UpdateLog => null;
    public string CheckForUpdatesNow() => "";

    public bool LibreOfficeRunning() => Os.AnyProcess("soffice.bin");

    // ---------------- updates of 364 LibreOffice ----------------

    public string UpdateScript => "update.sh";

    /// <summary>.NET restores the Unix permissions stored in the ZIP, so the app stays executable.</summary>
    public void Unzip(string zip, string dest) => System.IO.Compression.ZipFile.ExtractToDirectory(zip, dest, overwriteFiles: true);

    public void StartUpdate(string releaseRoot, string resultFile, bool relaunch) => Os.StartUpdateSh(releaseRoot, resultFile, relaunch);
}
