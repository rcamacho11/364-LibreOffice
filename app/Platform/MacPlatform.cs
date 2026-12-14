using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using LOHome.Core;

namespace LOHome.Platform;

public sealed partial class MacPlatform : IPlatform
{
    public string Name => "macOS";
    public string UiFont => Os.BundledFont;
    public string DataDir => Path.Combine(Os.Home, "Library", "Application Support", "364 LibreOffice");
    public bool DrawsTitleBar => true;
    public string CtrlLabel => "⌘";
    public string AltLabel => "⌥";
    public string ProfileDir => Path.Combine(Os.Home, "Library", "Application Support", "LibreOffice", "4");

    public string? FindSoffice() => Os.FirstExisting(
        "/Applications/LibreOffice.app/Contents/MacOS/soffice",
        Path.Combine(Os.Home, "Applications", "LibreOffice.app", "Contents", "MacOS", "soffice"));

    // macOS has no simple recent-files list to read; LibreOffice's own list is enough (see the plan).
    public FileSources FileSources(string? demoRoot) => Os.Sources(this, demoRoot);

    public bool UsesCommandKey => true;
    public void OpenWithDefaultApp(string path) => Os.Run("/usr/bin/open", path);

    // ---------------- file actions ----------------

    public bool HasRecycleBin => false;

    /// <summary>NSFileManager trashItemAtURL: the Finder's own Trash, so "Put Back" works, and no permission prompt.</summary>
    public void MoveToTrash(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path)) throw new FileNotFoundException("The file was not found.", path);
        var error = ObjC.TrashItem(path);
        if (error != null) throw new IOException(error);
    }

    public void ShowInFolder(string path) => Os.Run("/usr/bin/open", "-R", path);
    public void OpenFolder(string dir) => Os.Run("/usr/bin/open", dir);

    // The share sheet (NSSharingServicePicker) needs an NSView to hang from; left out for now, as the plan allows.
    public bool CanShare => false;
    public bool Share(string path) => false;

    // Finder's Get Info window. macOS asks once for permission to control Finder (NSAppleEventsUsageDescription).
    public bool CanShowProperties => true;
    public bool ShowProperties(string path)
    {
        var quoted = path.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var (code, _) = Os.RunAndWait("/usr/bin/osascript", TimeSpan.FromSeconds(30),
            "-e", $"tell application \"Finder\" to open information window of (POSIX file \"{quoted}\" as alias)",
            "-e", "tell application \"Finder\" to activate");
        return code == 0;
    }

    // ---------------- settings ----------------

    public bool CanOpenLanguageSettings => true;
    public void OpenLanguageSettings() => Os.Run("/usr/bin/open", "x-apple.systempreferences:com.apple.Localization-Settings.extension");

    /// <summary>CFBundleShortVersionString from LibreOffice.app/Contents/Info.plist (soffice is in Contents/MacOS).</summary>
    public string? LibreOfficeVersion(string? soffice)
    {
        try
        {
            if (soffice == null) return null;
            var plist = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(soffice)) ?? "", "Info.plist");
            return File.Exists(plist) ? PlistVersion(File.ReadAllText(plist)) : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    public static string? PlistVersion(string xml)
    {
        var m = Regex.Match(xml, @"<key>CFBundleShortVersionString</key>\s*<string>([^<]+)</string>");
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    // LibreOffice checks for its own updates on macOS (install.sh keeps its check on).
    public bool HasUpdater => false;
    public string? UpdateLog => null;
    public string CheckForUpdatesNow() => "";

    public bool LibreOfficeRunning() => Os.AnyProcess("soffice");

    /// <summary>Just enough Objective-C to call NSFileManager.</summary>
    static partial class ObjC
    {
        const string Lib = "/usr/lib/libobjc.A.dylib";

        [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr objc_getClass(string name);
        [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr sel_registerName(string name);
        [LibraryImport(Lib)] private static partial IntPtr objc_autoreleasePoolPush();
        [LibraryImport(Lib)] private static partial void objc_autoreleasePoolPop(IntPtr pool);
        [LibraryImport(Lib, EntryPoint = "objc_msgSend")] private static partial IntPtr Send(IntPtr target, IntPtr sel);
        [LibraryImport(Lib, EntryPoint = "objc_msgSend")] private static partial IntPtr Send(IntPtr target, IntPtr sel, IntPtr arg);
        [LibraryImport(Lib, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static partial bool SendTrash(IntPtr target, IntPtr sel, IntPtr url, IntPtr resultingUrl, out IntPtr error);

        static bool foundationLoaded;

        static IntPtr NSString(string s)
        {
            var utf8 = Marshal.StringToCoTaskMemUTF8(s);
            try { return Send(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), utf8); }
            finally { Marshal.FreeCoTaskMem(utf8); }
        }

        /// <summary>Moves a file to the Trash; returns null, or the system's error message.</summary>
        public static string? TrashItem(string path)
        {
            if (!foundationLoaded) { NativeLibrary.Load("/System/Library/Frameworks/Foundation.framework/Foundation"); foundationLoaded = true; }
            var pool = objc_autoreleasePoolPush();
            try
            {
                var url = Send(objc_getClass("NSURL"), sel_registerName("fileURLWithPath:"), NSString(path));
                var fm = Send(objc_getClass("NSFileManager"), sel_registerName("defaultManager"));
                if (SendTrash(fm, sel_registerName("trashItemAtURL:resultingItemURL:error:"), url, IntPtr.Zero, out var error)) return null;
                if (error == IntPtr.Zero) return "The file could not be moved to the Trash.";
                var desc = Send(error, sel_registerName("localizedDescription"));
                return Marshal.PtrToStringUTF8(Send(desc, sel_registerName("UTF8String"))) ?? "The file could not be moved to the Trash.";
            }
            finally { objc_autoreleasePoolPop(pool); }
        }
    }

    // ---------------- updates of 364 LibreOffice ----------------

    public string UpdateScript => "update.sh";

    /// <summary>ditto keeps the app bundle as CI built it (permissions, links, signature).</summary>
    public void Unzip(string zip, string dest)
    {
        var (code, output) = Os.RunAndWait("/usr/bin/ditto", TimeSpan.FromMinutes(2), "-x", "-k", zip, dest);
        if (code != 0) throw new IOException("Couldn't unpack the update: " + output.Trim());
    }

    public void StartUpdate(string releaseRoot, string resultFile, bool relaunch) => Os.StartUpdateSh(releaseRoot, resultFile, relaunch);
}
