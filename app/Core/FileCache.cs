using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LOHome.Core;

/// <summary>
/// filecache.tsv: the last known lists, so they show instantly at startup. One file per line:
/// "R" (recent) or "M" (my files), path, modified ticks, opened ticks, separated by tabs. Same format as the WPF app.
/// </summary>
public sealed class FileCache(string path)
{
    public string Path { get; } = path;

    public (List<Doc> Recent, List<Doc> Mine) Load()
    {
        var r = new List<Doc>(); var m = new List<Doc>();
        try
        {
            if (File.Exists(Path))
                foreach (var line in File.ReadAllLines(Path))
                {
                    var p = line.Split('\t');
                    if (p.Length < 4) continue;
                    var d = new Doc { Path = p[1], Modified = new DateTime(long.Parse(p[2])), Opened = new DateTime(long.Parse(p[3])) };
                    if (p[0] == "R") r.Add(d); else if (p[0] == "M") m.Add(d);
                }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or OverflowException or ArgumentException)
        {
            r.Clear(); m.Clear();   // a damaged cache counts as no cache; the background scan rebuilds it
        }
        return (r, m);
    }

    /// <summary>Writes to a temp file first, so a crash never leaves half a cache.</summary>
    public void Save(List<Doc> r, List<Doc> m)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            var lines = r.Select(d => "R\t" + d.Path + "\t" + d.Modified.Ticks + "\t" + d.Opened.Ticks)
                 .Concat(m.Select(d => "M\t" + d.Path + "\t" + d.Modified.Ticks + "\t" + d.Opened.Ticks));
            File.WriteAllLines(Path + ".tmp", lines);
            File.Move(Path + ".tmp", Path, overwrite: true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>A fingerprint of both lists; the UI redraws only when it changes.</summary>
    public static string Signature(List<Doc> r, List<Doc> m)
    {
        var sb = new StringBuilder();
        foreach (var d in r) sb.Append(d.Path).Append('|').Append(d.Modified.Ticks).Append('|').Append(d.Opened.Ticks).Append('\n');
        sb.Append("--\n");
        foreach (var d in m) sb.Append(d.Path).Append('|').Append(d.Modified.Ticks).Append('\n');
        return sb.ToString();
    }
}
