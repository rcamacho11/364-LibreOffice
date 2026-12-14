using System.Text;
using LOHome.Core;

namespace LOHome.Tests;

public class LoProfileTests
{
    internal const string Xcu = """
        <?xml version="1.0" encoding="UTF-8"?>
        <oor:items xmlns:oor="http://openoffice.org/2001/registry">
        <item oor:path="/org.openoffice.Office.Histories/Histories/org.openoffice.Office.Histories:HistoryInfo['PickList']/ItemList"><node oor:name="file:///{0}/Report%20Q4.docx" oor:op="replace"><prop oor:name="Title" oor:op="fuse"><value>Report</value></prop></node></item>
        <item oor:path="/org.openoffice.Office.Histories/Histories/org.openoffice.Office.Histories:HistoryInfo['PickList']/ItemList"><node oor:name="file:///{0}/Presupuesto%20a%C3%B1o.xlsx" oor:op="replace"><prop oor:name="Title" oor:op="fuse"><value>x</value></prop></node></item>
        <item oor:path="/org.openoffice.Office.Histories/Histories/org.openoffice.Office.Histories:HistoryInfo['PickList']/ItemList"><node oor:name="https://example.com/remote.docx" oor:op="replace"></node></item>
        <item oor:path="/org.openoffice.Office.Histories/Histories/org.openoffice.Office.Histories:HistoryInfo['PickList']/ItemList"><node oor:name="file:///{0}/Tom&amp;Jerry.odt" oor:op="replace"></node></item>
        <item oor:path="/org.openoffice.Office.Linguistic/General"><prop oor:name="UILocale" oor:op="fuse"><value>es</value></prop></item>
        <item oor:path="/org.openoffice.Office.Recovery/AutoSave"><prop oor:name="TimeIntervall" oor:op="fuse"><value>5</value></prop></item>
        <item oor:path="/org.openoffice.Office.Recovery/AutoSave"><prop oor:name="UserAutoSaveEnabled" oor:op="fuse"><value>false</value></prop></item>
        </oor:items>
        """;

    /// <summary>Writes a registrymodifications.xcu whose PickList points into dir.</summary>
    internal static LoProfile Write(TempDir t, string dir)
    {
        var url = dir.Replace('\\', '/').TrimStart('/');
        var p = t.File("profile/user/registrymodifications.xcu", content: Xcu.Replace("{0}", url));
        return new LoProfile(p);
    }

    [Fact]
    public void PickList_decodes_urls_and_skips_remote_files()
    {
        using var t = new TempDir();
        var list = Write(t, t.Path).PickList();
        Assert.Equal([t["Report Q4.docx"], t["Presupuesto año.xlsx"], t["Tom&Jerry.odt"]], list);
    }

    [Fact]
    public void Settings_ui_language_and_autosave()
    {
        using var t = new TempDir();
        var p = Write(t, t.Path);
        Assert.Equal("es", p.UiLocale());
        Assert.False(p.AutoSaveOn(out var min));
        Assert.Equal(5, min);
        Assert.Null(p.Setting("/org.openoffice.Office.Common/Misc", "Nothing"));
    }

    [Fact]
    public void A_missing_profile_means_defaults()
    {
        var p = LoProfile.InProfileDir("/nonexistent-profile-dir");
        Assert.Equal("", p.UiLocale());
        Assert.True(p.AutoSaveOn(out var min));
        Assert.Equal(1, min);
        Assert.Empty(p.PickList());
    }
}

public class LibreOfficeTests
{
    [Fact]
    public void IsOpen_looks_for_the_lock_file()
    {
        using var t = new TempDir();
        var f = t.File("a.docx");
        Assert.False(LibreOffice.IsOpen(f));
        t.File(".~lock.a.docx#");
        Assert.True(LibreOffice.IsOpen(f));
    }

    [Theory]
    [InlineData("program/soffice", "share/registry")]                       // Windows and Linux
    [InlineData("LibreOffice.app/Contents/MacOS/soffice", "LibreOffice.app/Contents/Resources/registry")]   // macOS
    public void InstalledLangs_from_langpack_files(string soffice, string registry)
    {
        using var t = new TempDir();
        t.File(Path.Combine(registry, "Langpack-en-US.xcd"));
        t.File(Path.Combine(registry, "Langpack-es.xcd"));
        t.File(Path.Combine(registry, "main.xcd"));
        var langs = LibreOffice.InstalledLangs(t.File(soffice));
        Assert.Equal(["en-US", "es"], langs.Order());
    }

    [Fact]
    public void InstalledLangs_follows_a_link_to_soffice()
    {
        using var t = new TempDir();
        t.File("lib/libreoffice/share/registry/Langpack-es.xcd");
        var real = t.File("lib/libreoffice/program/soffice");
        Directory.CreateDirectory(t["bin"]);
        File.CreateSymbolicLink(t["bin/soffice"], real);
        Assert.Equal(["es"], LibreOffice.InstalledLangs(t["bin/soffice"]));
    }

    [Fact]
    public void InstalledLangs_falls_back_to_english() =>
        Assert.Equal(["en-US"], LibreOffice.InstalledLangs(null));
}

public class OsRecentTests
{
    /// <summary>A minimal .lnk: header, optional ID list, and a LinkInfo with a Unicode (or ANSI) local base path.</summary>
    static byte[] Lnk(string basePath, string suffix = "", bool idList = false, bool unicode = true)
    {
        var b = new List<byte>();
        var header = new byte[0x4C];
        BitConverter.GetBytes(0x4C).CopyTo(header, 0);
        BitConverter.GetBytes((idList ? 1u : 0u) | 2u).CopyTo(header, 0x14);
        b.AddRange(header);
        if (idList) { b.AddRange(BitConverter.GetBytes((ushort)6)); b.AddRange(new byte[6]); }

        var enc = unicode ? Encoding.Unicode : Encoding.Latin1;
        var zero = unicode ? new byte[2] : new byte[1];
        int headerSize = unicode ? 0x24 : 0x1C;
        var baseBytes = enc.GetBytes(basePath).Concat(zero).ToArray();
        var sufBytes = enc.GetBytes(suffix).Concat(zero).ToArray();
        var li = new byte[headerSize];
        BitConverter.GetBytes(headerSize + baseBytes.Length + sufBytes.Length).CopyTo(li, 0);
        BitConverter.GetBytes(headerSize).CopyTo(li, 4);
        BitConverter.GetBytes(1).CopyTo(li, 8);   // VolumeIDAndLocalBasePath
        if (unicode)
        {
            BitConverter.GetBytes(headerSize).CopyTo(li, 0x1C);
            BitConverter.GetBytes(suffix.Length > 0 ? headerSize + baseBytes.Length : 0).CopyTo(li, 0x20);
        }
        else
        {
            BitConverter.GetBytes(headerSize).CopyTo(li, 0x10);
            BitConverter.GetBytes(suffix.Length > 0 ? headerSize + baseBytes.Length : 0).CopyTo(li, 0x18);
        }
        b.AddRange(li); b.AddRange(baseBytes); b.AddRange(sufBytes);
        return b.ToArray();
    }

    [Fact]
    public void Lnk_unicode_path() => Assert.Equal(@"C:\Users\me\Año\Report.docx", OsRecent.LnkTarget(Lnk(@"C:\Users\me\Año\Report.docx")));

    [Fact]
    public void Lnk_skips_the_id_list_and_joins_the_suffix() =>
        Assert.Equal(@"C:\Users\me\a.xlsx", OsRecent.LnkTarget(Lnk(@"C:\Users\me\", "a.xlsx", idList: true)));

    [Fact]
    public void Lnk_ansi_path_from_old_windows() => Assert.Equal(@"C:\old\b.doc", OsRecent.LnkTarget(Lnk(@"C:\old\b.doc", unicode: false)));

    [Fact]
    public void Lnk_rejects_other_files()
    {
        Assert.Null(OsRecent.LnkTarget(Encoding.ASCII.GetBytes("not a shortcut at all, just some text that is long enough to pass the size check........")));
        Assert.Null(OsRecent.LnkTarget(new byte[10]));
        var truncated = Lnk(@"C:\a.docx");
        Assert.Null(OsRecent.LnkTarget(truncated[..0x50]));
    }

    [Fact]
    public void Xbel_reads_files_newest_first()
    {
        using var t = new TempDir();
        var p = t.File("recently-used.xbel", content: """
            <?xml version="1.0" encoding="UTF-8"?>
            <xbel version="1.0" xmlns:bookmark="http://www.freedesktop.org/standards/desktop-bookmarks">
              <bookmark href="file:///home/me/Old%20one.docx" added="2026-01-01T10:00:00Z" modified="2026-01-01T10:00:00Z" visited="2026-01-01T10:00:00Z">
                <info/>
              </bookmark>
              <bookmark href="file:///home/me/New.ods" added="2026-01-01T10:00:00.123456Z" modified="2026-03-01T10:00:00.123456Z" visited="2026-02-01T10:00:00Z"/>
              <bookmark href="https://example.com/x.docx" added="2026-05-01T10:00:00Z"/>
            </xbel>
            """);
        var list = OsRecent.Xbel(p);
        Assert.Equal(["/home/me/New.ods", "/home/me/Old one.docx"], list.Select(x => x.Path));
        Assert.Equal(new DateTime(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc).ToLocalTime(), list[0].Opened, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Xbel_missing_file_is_empty() => Assert.Empty(OsRecent.Xbel("/nonexistent/recently-used.xbel"));
}
