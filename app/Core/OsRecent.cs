using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace LOHome.Core;

/// <summary>Readers for the files each OS keeps of recently used files.</summary>
public static partial class OsRecent
{
    /// <summary>Windows "Recent items": a .lnk per file opened or saved in any app, newest first (at most 500).</summary>
    public static IEnumerable<(string Path, DateTime Opened)> WindowsRecentFolder(string dir)
    {
        FileInfo[] links;
        try { links = new DirectoryInfo(dir).EnumerateFiles("*.lnk").OrderByDescending(f => f.LastWriteTimeUtc).Take(500).ToArray(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { yield break; }
        foreach (var lnk in links)
        {
            var target = LnkTarget(lnk.FullName);
            if (target != null) yield return (target, lnk.LastWriteTime);
        }
    }

    /// <summary>
    /// Reads the target path straight out of a Windows .lnk file (MS-SHLLINK format).
    /// Far faster than asking the shell for each shortcut. Null when it has no local path.
    /// </summary>
    public static string? LnkTarget(string file)
    {
        try { return LnkTarget(File.ReadAllBytes(file)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public static string? LnkTarget(byte[] b)
    {
        try
        {
            if (b.Length < 0x4C || BitConverter.ToInt32(b, 0) != 0x4C) return null;
            uint flags = BitConverter.ToUInt32(b, 0x14);
            int pos = 0x4C;
            if ((flags & 0x1) != 0) pos += 2 + BitConverter.ToUInt16(b, pos);          // HasLinkTargetIDList
            if ((flags & 0x2) == 0 || pos + 0x1C > b.Length) return null;               // HasLinkInfo
            int li = pos;
            int headerSize = BitConverter.ToInt32(b, li + 4);
            int liFlags = BitConverter.ToInt32(b, li + 8);
            if ((liFlags & 0x1) == 0) return null;                                       // VolumeIDAndLocalBasePath
            string basePath, suffix = "";
            if (headerSize >= 0x24)
            {
                int uBase = BitConverter.ToInt32(b, li + 0x1C), uSuf = BitConverter.ToInt32(b, li + 0x20);
                basePath = ReadZ(b, li + uBase, true); if (uSuf > 0) suffix = ReadZ(b, li + uSuf, true);
            }
            else
            {
                int aBase = BitConverter.ToInt32(b, li + 0x10), aSuf = BitConverter.ToInt32(b, li + 0x18);
                basePath = ReadZ(b, li + aBase, false); if (aSuf > 0) suffix = ReadZ(b, li + aSuf, false);
            }
            return string.IsNullOrEmpty(basePath) ? null : basePath + suffix;
        }
        catch (ArgumentException) { return null; }   // offsets past the end of a damaged file
    }

    static string ReadZ(byte[] b, int at, bool unicode)
    {
        if (at <= 0 || at >= b.Length) return "";
        int end = at;
        if (unicode)
        {
            while (end + 1 < b.Length && (b[end] != 0 || b[end + 1] != 0)) end += 2;
            return Encoding.Unicode.GetString(b, at, end - at);
        }
        while (end < b.Length && b[end] != 0) end++;
        // The ANSI path is only there in links from old Windows versions; Latin-1 keeps ASCII paths exact.
        return Encoding.Latin1.GetString(b, at, end - at);
    }

    /// <summary>
    /// Linux (freedesktop): ~/.local/share/recently-used.xbel, written by GTK apps and LibreOffice.
    /// Each &lt;bookmark href="file:///…" visited="…"&gt; is a file; the newest of modified/visited counts as opened.
    /// </summary>
    public static List<(string Path, DateTime Opened)> Xbel(string file)
    {
        var res = new List<(string, DateTime)>();
        string txt;
        try
        {
            if (!File.Exists(file)) return res;
            using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs);
            txt = sr.ReadToEnd();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return res; }

        foreach (Match m in Bookmark().Matches(txt))
        {
            var attrs = m.Groups[1].Value;
            var href = Attr(attrs, "href");
            if (href == null) continue;
            try
            {
                var uri = new Uri(WebUtility.HtmlDecode(href));
                if (!uri.IsFile) continue;
                var opened = DateTime.MinValue;
                foreach (var a in new[] { "added", "modified", "visited" })
                    if (DateTime.TryParse(Attr(attrs, a), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var t)
                        && t.ToLocalTime() > opened) opened = t.ToLocalTime();
                res.Add((uri.LocalPath, opened));
            }
            catch (UriFormatException) { }
        }
        return res.OrderByDescending(x => x.Item2).Take(500).ToList();
    }

    static string? Attr(string attrs, string name)
    {
        var m = Regex.Match(attrs, @"\b" + name + @"=""([^""]*)""");
        return m.Success ? m.Groups[1].Value : null;
    }

    [GeneratedRegex(@"<bookmark\b([^>]*)>")]
    private static partial Regex Bookmark();
}
