using System;
using System.Diagnostics;
using System.IO;
using LOHome.Platform;

namespace LOHome.Core;

/// <summary>The data folder (pins, file cache, settings.txt) and the test hooks that change where data comes from.</summary>
public static class AppData
{
    /// <summary>Set once at startup by <see cref="Init"/>.</summary>
    public static string Dir { get; private set; } = "";

    /// <summary>LOHOME_DEMO_ROOT=&lt;folder&gt; (README screenshots and tests): list only the files in that folder.</summary>
    public static string? DemoRoot { get; private set; }

    public static string PinFile => Path.Combine(Dir, "pinned.txt");
    public static string SettingsPath => Path.Combine(Dir, "settings.txt");
    /// <summary>Demo mode keeps its own cache in the temp folder, so it never touches the real one.</summary>
    public static string CacheFile => string.IsNullOrEmpty(DemoRoot)
        ? Path.Combine(Dir, "filecache.tsv")
        : Path.Combine(Path.GetTempPath(), "lohome-demo-cache.tsv");

    public static void Init(IPlatform platform)
    {
        Dir = platform.DataDir;
        var demo = Environment.GetEnvironmentVariable("LOHOME_DEMO_ROOT");
        DemoRoot = string.IsNullOrEmpty(demo) ? null : demo;
        if (OperatingSystem.IsWindows())
            MigrateFrom(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LibreOfficeHome"), Dir);
    }

    /// <summary>Copies pins, settings and the cache from the folder older versions used ("LibreOffice Home"), once.</summary>
    public static void MigrateFrom(string oldDir, string dir)
    {
        try
        {
            if (Directory.Exists(dir) || !Directory.Exists(oldDir)) return;
            Directory.CreateDirectory(dir);
            foreach (var f in new[] { "pinned.txt", "settings.txt", "filecache.tsv" })
                if (File.Exists(Path.Combine(oldDir, f))) File.Copy(Path.Combine(oldDir, f), Path.Combine(dir, f));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>LOHOME_TEST_TIMING=&lt;file&gt; (testing only): appends "ms since start, tab, event" lines.</summary>
    public static void TestLog(string what)
    {
        var log = Environment.GetEnvironmentVariable("LOHOME_TEST_TIMING");
        if (string.IsNullOrEmpty(log)) return;
        try
        {
            var ms = (long)(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;
            File.AppendAllText(log, $"{ms}\t{what}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
