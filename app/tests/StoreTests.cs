using LOHome.Core;

namespace LOHome.Tests;

public class SettingsTests
{
    [Fact]
    public void Read_write_and_overwrite()
    {
        using var t = new TempDir();
        var s = new SettingsFile(t["sub/settings.txt"]);
        Assert.Equal("system", s.Read("theme", "system"));
        s.Write("theme", "dark");
        s.Write("other", "1");
        s.Write("theme", "light");
        Assert.Equal("light", s.Read("theme", "system"));
        Assert.Equal("1", s.Read("other", ""));
        Assert.Single(File.ReadAllLines(s.Path), l => l.StartsWith("theme="));
    }

    [Fact]
    public void Reads_the_wpf_format_with_spaces()
    {
        using var t = new TempDir();
        var p = t.File("settings.txt", content: " theme = dark \r\nbroken line\r\n=nokey\r\n");
        Assert.Equal("dark", new SettingsFile(p).Read("theme", "system"));
    }
}

public class PinsTests
{
    [Fact]
    public void Toggle_saves_and_reloads()
    {
        using var t = new TempDir();
        var pins = new Pins(t["pinned.txt"]).Load();
        Assert.True(pins.Toggle("/a/b.docx"));
        Assert.True(pins.Toggle("/a/c.xlsx"));
        Assert.False(pins.Toggle("/a/b.docx"));
        var again = new Pins(t["pinned.txt"]).Load();
        Assert.False(again.Contains("/a/b.docx"));
        Assert.True(again.Contains("/a/c.xlsx"));
    }

    [Fact]
    public void Rename_and_remove_keep_the_file_in_step()
    {
        using var t = new TempDir();
        var pins = new Pins(t["pinned.txt"]).Load();
        pins.Toggle("/a/old.docx");
        pins.Rename("/a/old.docx", "/a/new.docx");
        pins.Rename("/a/not-pinned.docx", "/a/x.docx");   // no effect
        Assert.Equal(["/a/new.docx"], new Pins(t["pinned.txt"]).Load().ToArray());
        pins.Remove("/a/new.docx");
        Assert.Empty(new Pins(t["pinned.txt"]).Load().ToArray());
    }

    [Fact]
    public void Load_skips_blank_lines_and_marks_docs()
    {
        using var t = new TempDir();
        var pins = new Pins(t.File("pinned.txt", content: "/a/one.docx\n\n  \n /a/two.odt \n")).Load();
        var docs = new[] { new Doc { Path = "/a/one.docx" }, new Doc { Path = "/a/two.odt" }, new Doc { Path = "/a/three.ods", Pinned = true } };
        pins.Mark(docs);
        Assert.Equal([true, true, false], docs.Select(d => d.Pinned));
    }
}

public class FileCacheTests
{
    static Doc D(string p, int day) => new() { Path = p, Modified = new DateTime(2026, 1, day, 10, 0, 0), Opened = new DateTime(2026, 1, day, 11, 0, 0) };

    [Fact]
    public void Round_trip()
    {
        using var t = new TempDir();
        var cache = new FileCache(t["filecache.tsv"]);
        var r = new List<Doc> { D("/a/1.docx", 2), D("/a/2.xlsx", 1) };
        var m = new List<Doc> { D("/a/3.odp", 3) };
        cache.Save(r, m);
        Assert.False(File.Exists(cache.Path + ".tmp"));
        var (r2, m2) = cache.Load();
        Assert.Equal(FileCache.Signature(r, m), FileCache.Signature(r2, m2));
        Assert.Equal(r[0].Opened, r2[0].Opened);
    }

    [Fact]
    public void Missing_or_damaged_cache_is_empty()
    {
        using var t = new TempDir();
        Assert.Empty(new FileCache(t["none.tsv"]).Load().Recent);
        var bad = new FileCache(t.File("bad.tsv", content: "R\t/a/1.docx\t1\t2\nM\t/a/2.docx\tnot-a-number\t2\n"));
        var (r, m) = bad.Load();
        Assert.Empty(r);
        Assert.Empty(m);
    }

    [Fact]
    public void Reads_the_wpf_cache_format()
    {
        using var t = new TempDir();
        var c = new FileCache(t.File("filecache.tsv", content: "R\tC:\\Users\\me\\a.docx\t638000000000000000\t638000000000000001\r\nshort\r\nM\tC:\\Users\\me\\b.xlsx\t638000000000000002\t638000000000000002\r\n"));
        var (r, m) = c.Load();
        Assert.Equal(@"C:\Users\me\a.docx", Assert.Single(r).Path);
        Assert.Equal(638000000000000002, Assert.Single(m).Modified.Ticks);
    }

    [Fact]
    public void Signature_changes_with_times_and_order()
    {
        var a = new List<Doc> { D("/a/1.docx", 1), D("/a/2.docx", 2) };
        var b = new List<Doc> { D("/a/2.docx", 2), D("/a/1.docx", 1) };
        var c = new List<Doc> { D("/a/1.docx", 1), D("/a/2.docx", 3) };
        Assert.NotEqual(FileCache.Signature(a, []), FileCache.Signature(b, []));
        Assert.NotEqual(FileCache.Signature(a, []), FileCache.Signature(c, []));
        Assert.NotEqual(FileCache.Signature(a, []), FileCache.Signature([], a));
        Assert.Equal(FileCache.Signature(a, []), FileCache.Signature([D("/a/1.docx", 1), D("/a/2.docx", 2)], []));
    }

    [Fact]
    public void Migrates_the_old_data_folder_once()
    {
        using var t = new TempDir();
        t.File("old/pinned.txt", content: "/a.docx");
        t.File("old/settings.txt", content: "theme=dark");
        AppData.MigrateFrom(t["old"], t["new"]);
        Assert.Equal("/a.docx", File.ReadAllText(t["new/pinned.txt"]));
        File.WriteAllText(t["old/settings.txt"], "theme=light");
        AppData.MigrateFrom(t["old"], t["new"]);   // the new folder exists now: nothing is copied again
        Assert.Equal("theme=dark", File.ReadAllText(t["new/settings.txt"]));
    }
}
