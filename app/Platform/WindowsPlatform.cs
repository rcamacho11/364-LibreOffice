using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LOHome.Core;

namespace LOHome.Platform;

public sealed partial class WindowsPlatform : IPlatform
{
    public string Name => "Windows";
    // Same as the WPF app; the bundled font only if neither Segoe font is there.
    public string UiFont => "Segoe UI Variable Text, Segoe UI, " + Os.BundledFont;
    // Keep today's folder, so pins and the cache carry over from the WPF app.
    public string DataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "364 LibreOffice");
    public bool DrawsTitleBar => false;
    public string CtrlLabel => "Ctrl";
    public string AltLabel => "Alt";
    public string ProfileDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LibreOffice", "4");

    // App Paths, then the UNO install path, then the default folder (the WPF app's FindSoffice).
    public string? FindSoffice()
    {
        if (OperatingSystem.IsWindows())
            foreach (var view in new[] { Microsoft.Win32.RegistryView.Registry64, Microsoft.Win32.RegistryView.Registry32 })
            {
                var p = FromRegistry(view);
                if (p != null) return p;
            }
        return Os.FirstExisting(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LibreOffice", "program", "soffice.exe"));
    }

    [SupportedOSPlatform("windows")]
    static string? FromRegistry(Microsoft.Win32.RegistryView view)
    {
        try
        {
            using var hk = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, view);
            using (var k = hk.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\soffice.exe"))
                if (k?.GetValue("") is string p && File.Exists(p)) return p;
            using (var k = hk.OpenSubKey(@"SOFTWARE\LibreOffice\UNO\InstallPath"))
                if (k?.GetValue("") is string dir && File.Exists(Path.Combine(dir, "soffice.exe"))) return Path.Combine(dir, "soffice.exe");
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
        return null;
    }

    public FileSources FileSources(string? demoRoot)
    {
        var recent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
        return Os.Sources(this, demoRoot, () => OsRecent.WindowsRecentFolder(recent), new WatchSpec(recent, "*.lnk", false));
    }

    public bool UsesCommandKey => false;
    public void OpenWithDefaultApp(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();

    // ---------------- file actions ----------------

    public bool HasRecycleBin => true;

    public void MoveToTrash(string path)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        // The same call the WPF app makes; it is SHFileOperation with FOF_ALLOWUNDO underneath.
        try
        {
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
        }
        catch (OperationCanceledException e) { throw new IOException(e.Message, e); }
    }

    public void ShowInFolder(string path) => Os.Run("explorer.exe", "/select," + path);

    public void OpenFolder(string dir) => Os.Run("explorer.exe", dir);

    public bool CanShare => true;
    // The verbs File Explorer runs: the Windows share sheet, and the Properties window.
    public bool Share(string path) => File.Exists(path) && Verb(path, "Windows.ModernShare");
    public bool CanShowProperties => true;
    public bool ShowProperties(string path) => Verb(path, "properties");

    const uint SEE_MASK_INVOKEIDLIST = 0x0C, SEE_MASK_NOASYNC = 0x100, SEE_MASK_FLAG_NO_UI = 0x400;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct ShellExecuteInfo
    {
        public int cbSize; public uint fMask; public IntPtr hwnd;
        public IntPtr lpVerb, lpFile, lpParameters, lpDirectory;
        public int nShow; public IntPtr hInstApp, lpIDList, lpClass, hkeyClass; public uint dwHotKey; public IntPtr hIconOrMonitor, hProcess;
    }

    [LibraryImport("shell32.dll", EntryPoint = "ShellExecuteExW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShellExecuteEx(ref ShellExecuteInfo info);

    static bool Verb(string path, string verb)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var v = Marshal.StringToHGlobalUni(verb);
        var f = Marshal.StringToHGlobalUni(path);
        try
        {
            var info = new ShellExecuteInfo
            {
                cbSize = Marshal.SizeOf<ShellExecuteInfo>(), fMask = SEE_MASK_INVOKEIDLIST | SEE_MASK_NOASYNC | SEE_MASK_FLAG_NO_UI,
                lpVerb = v, lpFile = f, nShow = 1,
            };
            return ShellExecuteEx(ref info);
        }
        finally { Marshal.FreeHGlobal(v); Marshal.FreeHGlobal(f); }
    }

    // ---------------- settings ----------------

    public bool CanOpenLanguageSettings => true;
    public void OpenLanguageSettings() => OpenWithDefaultApp("ms-settings:regionlanguage");

    public string? LibreOfficeVersion(string? soffice)
    {
        if (soffice == null) return null;
        var bin = Path.Combine(Path.GetDirectoryName(soffice) ?? "", "soffice.bin");
        try { return File.Exists(bin) ? FileVersionInfo.GetVersionInfo(bin).ProductVersion : null; }
        catch (IOException) { return null; }
    }

    public bool HasUpdater => true;
    // Written by the scheduled updater that install.ps1 sets up.
    public string? UpdateLog => @"C:\ProgramData\LibreOfficeAutoUpdate\update.log";

    public string CheckForUpdatesNow()
    {
        var winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe");
        var (code, o) = Os.RunAndWait(winget, TimeSpan.FromMinutes(15), "upgrade", "--id", "TheDocumentFoundation.LibreOffice", "--exact", "--source", "winget",
            "--silent", "--accept-package-agreements", "--accept-source-agreements", "--disable-interactivity");
        return UpdateMessage(code, o);
    }

    /// <summary>winget's output in the WPF app's words.</summary>
    public static string UpdateMessage(int code, string output)
    {
        if (code == -1 && output.Length == 0) return "Could not check for updates right now. It will be tried again automatically.";
        if (new[] { "No available upgrade", "No newer package", "No applicable upgrade" }.Any(output.Contains)) return "You have the latest version of LibreOffice.";
        if (output.Contains("Successfully installed")) return "LibreOffice was updated successfully.";
        return "The update could not be completed right now. It will be tried again automatically.";
    }

    public bool LibreOfficeRunning() => Os.AnyProcess("soffice.bin");

    // ---------------- updates of 364 LibreOffice ----------------

    public string UpdateScript => "update.ps1";

    public void Unzip(string zip, string dest) => System.IO.Compression.ZipFile.ExtractToDirectory(zip, dest, overwriteFiles: true);

    public void StartUpdate(string releaseRoot, string resultFile, bool relaunch)
    {
        var args = new List<string> { "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden",
            "-File", Path.Combine(releaseRoot, "scripts", "update.ps1"),
            "-WaitPid", Environment.ProcessId.ToString(), "-ResultFile", resultFile };
        if (relaunch) args.Add("-Relaunch");
        var psi = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        Process.Start(psi)?.Dispose();
    }
}
