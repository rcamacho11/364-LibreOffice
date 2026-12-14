using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LOHome.Core;

/// <summary>Pinned files: one path per line in pinned.txt, the same file as the WPF app. Thread-safe.</summary>
public sealed class Pins(string path)
{
    readonly HashSet<string> set = new(Paths.Comparer);
    readonly object gate = new();

    public string Path { get; } = path;

    public Pins Load()
    {
        lock (gate)
        {
            set.Clear();
            try
            {
                if (File.Exists(Path))
                    foreach (var l in File.ReadAllLines(Path))
                        if (l.Trim().Length > 0) set.Add(l.Trim());
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return this;
    }

    public bool Contains(string p) { lock (gate) return set.Contains(p); }

    public string[] ToArray() { lock (gate) return set.ToArray(); }

    /// <summary>Pins or unpins a file and saves. Returns true if the file is now pinned.</summary>
    public bool Toggle(string p)
    {
        lock (gate)
        {
            bool pinned = set.Add(p) || !set.Remove(p);
            Save();
            return pinned;
        }
    }

    /// <summary>Keeps a pin when its file is renamed or moved.</summary>
    public void Rename(string from, string to)
    {
        lock (gate) { if (set.Remove(from)) { set.Add(to); Save(); } }
    }

    /// <summary>Drops a pin when its file is deleted.</summary>
    public void Remove(string p)
    {
        lock (gate) { if (set.Remove(p)) Save(); }
    }

    /// <summary>Sets Doc.Pinned on every doc from the pin list.</summary>
    public void Mark(IEnumerable<Doc> docs)
    {
        lock (gate) foreach (var d in docs) d.Pinned = set.Contains(d.Path);
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllLines(Path, set);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
