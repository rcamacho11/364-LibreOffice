using LOHome.Core;

namespace LOHome.Tests;

public class FileIndexTests
{
    static readonly DateTime Day = new(2026, 12, 1, 12, 0, 0);

    [Fact]
    public void Scan_finds_documents_and_skips_the_rest()
    {
        using var t = new TempDir();
        t.File("a.docx", Day);
        t.File("b.XLSX", Day.AddHours(1));
        t.File("notes.txt", Day);                    // .txt only through Recent, never in My files
        t.File("photo.jpg", Day);
        t.File("~$a.docx", Day);                     // Word's owner file
        t.File(".~lock.a.docx#", Day);               // LibreOffice's lock file
        t.File(".hidden/c.odt", Day);
        t.File("node_modules/pkg/d.odt", Day);
        t.File("Some.app/Contents/e.odt", Day);      // macOS app bundle
        t.File("1/2/3/4/deep.ods", Day.AddHours(-1));  // 4 folders down: found
        t.File("1/2/3/4/5/too-deep.ods", Day);        // 5 down: not
        var names = FileIndex.ScanMyFiles([t.Path]).Select(d => d.Name);
        Assert.Equal(["b.XLSX", "a.docx", "deep.ods"], names);   // newest first
    }

    [Fact]
    public void Scan_lists_a_file_once_when_roots_overlap()
    {
        using var t = new TempDir();
        t.File("sub/a.docx", Day);
        Assert.Single(FileIndex.ScanMyFiles([t.Path, t["sub"]]));
    }

    [Fact]
    public void Recent_merges_os_list_picklist_and_pins()
    {
        using var t = new TempDir();
        var docs = t["docs"];
        var report = t.File("docs/Report Q4.docx", Day);
        var budget = t.File("docs/Presupuesto año.xlsx", Day.AddDays(-3));
        var pinned = t.File("other/pinned.odp", Day.AddDays(-10));
        var fromOs = t.File("other/from-os.pdf", Day.AddDays(-20));
        var src = new FileSources
        {
            Profile = LoProfileTests.Write(t, docs),                           // PickList: Report, Presupuesto, Tom&Jerry (missing)
            OsRecent = () => [(fromOs, Day.AddDays(1)), (report, Day.AddDays(-1)), ("/nonexistent/x.docx", Day), (t.File("other/a.zip"), Day)],
        };
        var recent = FileIndex.LoadRecent(src, [pinned, "/nonexistent/pin.docx"]);
        Assert.Equal([fromOs, report, budget, pinned], recent.Select(d => d.Path));
        Assert.Equal(Day.AddDays(1), recent[0].Opened);   // opened time from the OS list, newer than its modified time
        Assert.Equal(Day, recent[1].Opened);              // opened before it was last changed: the change counts
    }

    [Fact]
    public void Demo_mode_recent_is_the_8_newest_files()
    {
        using var t = new TempDir();
        for (int i = 0; i < 10; i++) t.File($"f{i}.docx", Day.AddHours(i));
        var recent = FileIndex.LoadRecent(new FileSources { Roots = [t.Path], Demo = true }, []);
        Assert.Equal(8, recent.Count);
        Assert.Equal("f9.docx", recent[0].Name);
    }

    [Theory]
    [InlineData("/a/b.docx", true)]
    [InlineData("/a/folder", true)]
    [InlineData("/r/x.lnk", true)]
    [InlineData("/p/registrymodifications.xcu", true)]
    [InlineData("/s/recently-used.xbel", true)]
    [InlineData("/a/.~lock.b.docx#", false)]
    [InlineData("/a/~$b.docx", false)]
    [InlineData("/a/photo.jpg", false)]
    public void Relevant_changes(string path, bool expected) => Assert.Equal(expected, FileIndex.Relevant(path));

    static (FileIndex Index, Pins Pins) NewIndex(TempDir t, string root)
    {
        var pins = new Pins(t["data/pinned.txt"]).Load();
        var index = new FileIndex(new FileSources { Roots = [root], Demo = true }, new FileCache(t["data/filecache.tsv"]), pins)
        {
            Debounce = TimeSpan.FromMilliseconds(100),
        };
        return (index, pins);
    }

    [Fact]
    public void Refresh_reports_changes_saves_the_cache_and_marks_pins()
    {
        using var t = new TempDir();
        var a = t.File("files/a.docx", Day);
        var (index, pins) = NewIndex(t, t["files"]);
        using var _ = index;
        pins.Toggle(a);
        int changed = 0; index.Changed += () => changed++;

        Assert.True(index.RefreshNow());
        Assert.False(index.RefreshNow());   // nothing changed on disk: no redraw
        Assert.Equal(1, changed);
        Assert.True(index.Mine.Single().Pinned);
        Assert.True(index.LastRefreshMs >= 0);

        // A second index starts from the cache, before any scan.
        var (second, _) = NewIndex(t, t["files"]);
        using var __ = second;
        second.LoadCache();
        Assert.Equal(a, second.Mine.Single().Path);
        Assert.True(second.Mine.Single().Pinned);
        Assert.False(second.RefreshNow());   // the cache was up to date
    }

    [Fact]
    public void Filter_search_tabs_and_kinds()
    {
        using var t = new TempDir();
        t.File("f/Budget 2026.xlsx", Day.AddHours(3));
        var report = t.File("f/Report.docx", Day.AddHours(2));
        t.File("f/budget notes.odt", Day.AddHours(1));
        t.File("f/Slides.pptx", Day);
        var (index, pins) = NewIndex(t, t["f"]);
        using var _ = index;
        index.RefreshNow();
        pins.Toggle(report);
        index.PinsChanged();

        Assert.Equal(["Budget 2026.xlsx", "budget notes.odt"], index.Filter("  BUDGET ", "recent").Select(d => d.Name));
        Assert.Equal(["Report.docx"], index.Filter("", "pinned").Select(d => d.Name));
        Assert.Equal(4, index.Filter("", "mine").Count);
        Assert.Equal(4, index.Filter("", "recent").Count);
        Assert.Equal(["Report.docx", "budget notes.odt"], index.OfKind(DocKind.Writer).Select(d => d.Name));
        Assert.Empty(index.OfKind(DocKind.Draw));
    }

    [Fact]
    public async Task Watchers_pick_up_added_and_deleted_files()
    {
        using var t = new TempDir();
        t.File("w/a.docx", Day);
        var (index, _) = NewIndex(t, t["w"]);
        using var _i = index;
        index.RefreshNow();
        index.StartWatching();

        var added = Path.Combine(t["w"], "sub", "ZZ-speedtest.docx");
        await WaitFor(index, () => index.Mine.Any(d => d.Name == "ZZ-speedtest.docx"), () => t.File("w/sub/ZZ-speedtest.docx"));
        await WaitFor(index, () => index.Mine.All(d => d.Name != "ZZ-speedtest.docx"), () => File.Delete(added));
        await WaitFor(index, () => index.Mine.Any(d => d.Name == "renamed.docx"), () => File.Move(t["w/a.docx"], t["w/renamed.docx"]));
    }

    /// <summary>Makes a change and waits up to 3 s (the app tests' limit) for the index to show it.</summary>
    static async Task WaitFor(FileIndex index, Func<bool> done, Action change)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnChanged() { if (done()) tcs.TrySetResult(); }
        index.Changed += OnChanged;
        try
        {
            change();
            var finished = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(3)));
            Assert.True(finished == tcs.Task && done(), "the index didn't pick up the change within 3 s");
        }
        finally { index.Changed -= OnChanged; }
    }

    [Fact]
    public void Requests_in_quick_succession_scan_once()
    {
        using var t = new TempDir();
        t.File("q/a.docx", Day);
        var (index, _) = NewIndex(t, t["q"]);
        using var _i = index;
        int changed = 0; index.Changed += () => Interlocked.Increment(ref changed);
        for (int i = 0; i < 20; i++) index.RequestRefresh();
        SpinWait.SpinUntil(() => Volatile.Read(ref changed) > 0, TimeSpan.FromSeconds(3));
        Thread.Sleep(400);
        Assert.Equal(1, changed);
    }

    [Fact]
    public void A_failing_source_does_not_end_the_app_and_the_next_scan_works()
    {
        using var t = new TempDir();
        t.File("s/a.docx", Day);
        bool fail = true;
        var src = new FileSources
        {
            Roots = [t["s"]],
            OsRecent = () => fail ? throw new InvalidOperationException("broken recent list") : [],
        };
        using var index = new FileIndex(src, new FileCache(t["c.tsv"]), new Pins(t["p.txt"])) { Debounce = TimeSpan.FromMilliseconds(50) };
        index.RequestRefresh();
        Thread.Sleep(500);                 // on the old code the timer thread's exception ended the test run here
        Assert.Empty(index.Mine);

        fail = false;
        int changed = 0; index.Changed += () => Interlocked.Increment(ref changed);
        index.RequestRefresh();
        Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref changed) > 0, TimeSpan.FromSeconds(3)));
        Assert.Single(index.Mine);
    }

    [Fact]
    public async Task Dispose_while_files_are_changing_returns_promptly()
    {
        using var t = new TempDir();
        Directory.CreateDirectory(t["busy"]);
        var index = new FileIndex(new FileSources { Roots = [t["busy"]] }, new FileCache(t["c.tsv"]), new Pins(t["p.txt"])) { Debounce = TimeSpan.Zero };
        index.StartWatching();
        var ct = TestContext.Current.CancellationToken;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var writer = Task.Run(() => { for (int i = 0; !stop.IsCancellationRequested; i++) File.WriteAllText(Path.Combine(t["busy"], $"f{i % 20}.docx"), "x"); }, ct);
        await Task.Delay(300, ct);
        var disposing = Task.Run(index.Dispose, ct);
        Assert.Same(disposing, await Task.WhenAny(disposing, Task.Delay(TimeSpan.FromSeconds(5), ct)));   // else Dispose hung
        index.RequestRefresh();             // after Dispose: ignored, no exception
        stop.Cancel();
        await writer;
    }

    [Fact]
    public async Task Concurrent_refreshes_end_with_the_newest_files()
    {
        using var t = new TempDir();
        for (int i = 0; i < 50; i++) t.File($"m/f{i}.docx", Day.AddMinutes(i));
        using var index = new FileIndex(new FileSources { Roots = [t["m"]] }, new FileCache(t["c.tsv"]), new Pins(t["p.txt"]));
        var last = t["m/newest.docx"];
        var tasks = Enumerable.Range(0, 8).Select(i => Task.Run(() =>
        {
            if (i == 4) t.File("m/newest.docx", Day.AddDays(1));
            index.RefreshNow();
        }, TestContext.Current.CancellationToken)).ToArray();
        await Task.WhenAll(tasks);
        index.RefreshNow();
        Assert.Equal(last, index.Mine[0].Path);
        Assert.Equal(51, index.Mine.Count);
    }
}
