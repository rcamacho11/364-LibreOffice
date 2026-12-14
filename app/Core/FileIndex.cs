using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace LOHome.Core;

/// <summary>A folder to watch for changes, and the file name pattern to watch in it.</summary>
public readonly record struct WatchSpec(string Dir, string Filter, bool Subfolders);

/// <summary>Where the lists come from. <see cref="Platform.IPlatform.FileSources"/> builds the one for this computer.</summary>
public sealed class FileSources
{
    /// <summary>Folders scanned for My files (Documents, Desktop, Downloads, OneDrive), and watched.</summary>
    public IReadOnlyList<string> Roots { get; init; } = [];

    /// <summary>LibreOffice's profile, for its recent-documents list.</summary>
    public LoProfile? Profile { get; init; }

    /// <summary>The OS's own recent files, newest first, if the OS keeps such a list.</summary>
    public Func<IEnumerable<(string Path, DateTime Opened)>>? OsRecent { get; init; }

    /// <summary>Extra things to watch besides the roots: the OS recent list and LibreOffice's profile.</summary>
    public IReadOnlyList<WatchSpec> Watches { get; init; } = [];

    /// <summary>Demo mode (LOHOME_DEMO_ROOT): Recent is simply the 8 newest files in the roots.</summary>
    public bool Demo { get; init; }
}

/// <summary>
/// The Recent and My files lists: shown instantly from the cache, refreshed in the background,
/// and kept up to date by folder watchers (the WPF app's data section, without the UI).
/// </summary>
public sealed class FileIndex : IDisposable
{
    sealed record Lists(List<Doc> Recent, List<Doc> Mine);

    readonly FileSources src;
    readonly FileCache cache;
    readonly Pins pins;
    readonly Timer debounce;
    readonly object refreshLock = new();
    readonly object scanLock = new();   // one scan at a time, so an older result never replaces a newer one
    readonly List<FileSystemWatcher> watchers = [];
    bool refreshRunning, refreshPending, disposed;
    string lastSignature = "";
    volatile Lists lists = new([], []);

    public FileIndex(FileSources src, FileCache cache, Pins pins)
    {
        this.src = src; this.cache = cache; this.pins = pins;
        debounce = new Timer(_ => RunRefresh());
    }

    /// <summary>How long to wait after the last change before scanning, so a burst of changes scans once.</summary>
    public TimeSpan Debounce { get; init; } = TimeSpan.FromMilliseconds(300);

    /// <summary>Raised when the lists change. Runs on a background thread: the UI must move to its own thread.</summary>
    public event Action? Changed;

    public IReadOnlyList<Doc> Recent => lists.Recent;
    public IReadOnlyList<Doc> Mine => lists.Mine;

    /// <summary>How long the last scan took, for diagnostics and tests; -1 before the first one.</summary>
    public long LastRefreshMs { get; private set; } = -1;

    /// <summary>Both lists, each file once.</summary>
    public IEnumerable<Doc> All()
    {
        var l = lists;
        return l.Recent.Concat(l.Mine).DistinctBy(d => d.Path, Paths.Comparer);
    }

    /// <summary>What the home page lists: search results across all files, else the Recent, Pinned or My files tab.</summary>
    public List<Doc> Filter(string query, string view)
    {
        var q = query.Trim();
        var l = lists;
        IEnumerable<Doc> res =
            q.Length > 0 ? All().Where(d => d.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).OrderByDescending(d => d.Modified)
            : view == "pinned" ? l.Recent.Where(d => d.Pinned)
            : view == "mine" ? l.Mine
            : l.Recent;
        return res.Take(200).ToList();
    }

    /// <summary>What a category page lists: every file of that kind, newest first.</summary>
    public List<Doc> OfKind(DocKind kind) =>
        All().Where(d => kind.Exts.Contains(d.Ext)).OrderByDescending(d => d.Modified).Take(300).ToList();

    /// <summary>Shows the last known lists immediately (call at startup, before the first refresh).</summary>
    public void LoadCache()
    {
        var (r, m) = cache.Load();
        lock (refreshLock) lastSignature = FileCache.Signature(r, m);
        Apply(r, m);
    }

    /// <summary>Re-reads Pinned for every file after a pin changes, and tells the UI.</summary>
    public void PinsChanged()
    {
        pins.Mark(All());
        Changed?.Invoke();
    }

    /// <summary>Asks for a refresh soon; changes that come in quick succession are scanned once.</summary>
    public void RequestRefresh()
    {
        lock (refreshLock) { if (!disposed) debounce.Change(Debounce, Timeout.InfiniteTimeSpan); }
    }

    /// <summary>Scans now, on this thread. Returns true if the lists changed. Used by tests and RequestRefresh.</summary>
    public bool RefreshNow()
    {
        lock (scanLock) return Scan();
    }

    bool Scan()
    {
        var sw = Stopwatch.StartNew();
        List<Doc> r, m;
        try { r = LoadRecent(src, pins.ToArray()); m = ScanMyFiles(src.Roots); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        LastRefreshMs = sw.ElapsedMilliseconds;
        AppData.TestLog("scan done in " + LastRefreshMs + " ms");

        var sig = FileCache.Signature(r, m);
        lock (refreshLock)
        {
            if (sig == lastSignature) return false;
            lastSignature = sig;
        }
        Apply(r, m);
        cache.Save(r, m);
        return true;
    }

    void RunRefresh()
    {
        lock (refreshLock)
        {
            if (disposed) return;
            if (refreshRunning) { refreshPending = true; return; }
            refreshRunning = true;
        }
        try { RefreshNow(); }
        catch (Exception e)
        {
            // This runs on a timer thread, where an exception would end the app. Keep the last lists; the next change retries.
            AppData.TestLog("scan failed: " + e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            bool again;
            lock (refreshLock) { refreshRunning = false; again = refreshPending; refreshPending = false; }
            if (again) RequestRefresh();
        }
    }

    void Apply(List<Doc> r, List<Doc> m)
    {
        pins.Mark(r.Concat(m));
        lists = new Lists(r, m);
        AppData.TestLog("shown recent=" + r.Count + " mine=" + m.Count + (r.Concat(m).Any(x => x.Path.EndsWith("ZZ-speedtest.docx")) ? " +NEWFILE" : ""));
        Changed?.Invoke();
    }

    /// <summary>Watches the roots, the OS recent list and LibreOffice's profile; any relevant change asks for a refresh.</summary>
    public void StartWatching()
    {
        foreach (var root in src.Roots) Watch(new WatchSpec(root, "*", true));
        foreach (var w in src.Watches) Watch(w);
    }

    void Watch(WatchSpec spec)
    {
        try
        {
            if (!Directory.Exists(spec.Dir)) return;
            var w = new FileSystemWatcher(spec.Dir, spec.Filter)
            {
                IncludeSubdirectories = spec.Subfolders,
                InternalBufferSize = 65536,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite,
            };
            FileSystemEventHandler h = (_, e) => { if (Relevant(e.FullPath)) RequestRefresh(); };
            w.Created += h; w.Changed += h; w.Deleted += h;
            w.Renamed += (_, e) => { if (Relevant(e.FullPath) || Relevant(e.OldFullPath)) RequestRefresh(); };
            w.Error += (_, _) => RequestRefresh();   // the buffer overflowed: rescan everything
            lock (refreshLock)
            {
                if (disposed) { w.Dispose(); return; }
                w.EnableRaisingEvents = true;
                watchers.Add(w);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or PlatformNotSupportedException) { }
    }

    public void Dispose()
    {
        FileSystemWatcher[] toStop;
        lock (refreshLock)
        {
            if (disposed) return;
            disposed = true;
            toStop = watchers.ToArray();
            watchers.Clear();
        }
        // Outside the lock: stopping a watcher can wait for its event handlers, and they take the lock (RequestRefresh).
        foreach (var w in toStop) { w.EnableRaisingEvents = false; w.Dispose(); }
        debounce.Dispose();
    }

    // ---------------- sources ----------------

    /// <summary>True if a change to this path can change the lists (a document, a folder, or a recent-files list).</summary>
    public static bool Relevant(string path)
    {
        var n = Path.GetFileName(path) ?? "";
        if (n.StartsWith(".~lock") || n.StartsWith("~$")) return false;
        var e = Path.GetExtension(n).ToLowerInvariant();
        return e.Length == 0 || e is ".lnk" or ".xcu" or ".xbel" || DocExts.Contains(e);
    }

    static HashSet<string> DocExts => DocKind.DocExts;

    /// <summary>Recent: the OS recent list, then LibreOffice's PickList, then pinned files; newest first, at most 300.</summary>
    public static List<Doc> LoadRecent(FileSources src, string[] pinList)
    {
        if (src.Demo) return ScanMyFiles(src.Roots).Take(8).ToList();
        var seen = new Dictionary<string, Doc>(Paths.Comparer);
        if (src.OsRecent != null)
            foreach (var (p, opened) in src.OsRecent()) Add(seen, p, opened);
        if (src.Profile != null)
            foreach (var p in src.Profile.PickList()) Add(seen, p, DateTime.MinValue);
        foreach (var p in pinList) Add(seen, p, DateTime.MinValue);
        return seen.Values.OrderByDescending(d => d.Opened).ThenByDescending(d => d.Modified).Take(300).ToList();
    }

    static void Add(Dictionary<string, Doc> seen, string p, DateTime opened)
    {
        if (string.IsNullOrEmpty(p)) return;
        if (seen.TryGetValue(p, out var existing)) { if (opened > existing.Opened) existing.Opened = opened; return; }
        if (!DocExts.Contains(Path.GetExtension(p))) return;
        try
        {
            var fi = new FileInfo(p);
            if (!fi.Exists) return;
            var mod = fi.LastWriteTime;
            seen[p] = new Doc { Path = fi.FullName, Modified = mod, Opened = opened > mod ? opened : mod };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
    }

    /// <summary>My files: documents in the roots and up to 4 folders down, newest first, at most 1000.</summary>
    public static List<Doc> ScanMyFiles(IEnumerable<string> roots)
    {
        var res = new List<Doc>();
        foreach (var dir in roots) Walk(new DirectoryInfo(dir), 0, res);
        return res.DistinctBy(d => d.Path, Paths.Comparer).OrderByDescending(d => d.Modified).Take(1000).ToList();
    }

    static void Walk(DirectoryInfo dir, int depth, List<Doc> res)
    {
        if (depth > 4 || res.Count > 5000) return;
        try
        {
            foreach (var fsi in dir.EnumerateFileSystemInfos())
            {
                var n = fsi.Name;
                if (fsi is DirectoryInfo di)
                {
                    if (n.StartsWith('.') || n.Equals("node_modules", StringComparison.OrdinalIgnoreCase)) continue;
                    if ((di.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue;
                    if (n.EndsWith(".app", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".photoslibrary", StringComparison.OrdinalIgnoreCase)) continue;   // macOS bundles
                    Walk(di, depth + 1, res);
                }
                else
                {
                    if (n.StartsWith("~$") || n.StartsWith(".~lock")) continue;
                    var e = fsi.Extension.ToLowerInvariant();
                    if (e != ".txt" && DocExts.Contains(e)) res.Add(new Doc { Path = fsi.FullName, Modified = fsi.LastWriteTime, Opened = fsi.LastWriteTime });
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
    }
}
