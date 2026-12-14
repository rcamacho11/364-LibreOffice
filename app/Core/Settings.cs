using System;
using System.IO;
using System.Linq;

namespace LOHome.Core;

/// <summary>A key=value file, one setting per line: the same format as the WPF app's settings.txt.</summary>
public sealed class SettingsFile(string path)
{
    public string Path { get; } = path;

    public string Read(string key, string def)
    {
        try
        {
            if (File.Exists(Path))
                foreach (var l in File.ReadAllLines(Path))
                {
                    var i = l.IndexOf('=');
                    if (i > 0 && l[..i].Trim() == key) return l[(i + 1)..].Trim();
                }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return def;
    }

    public void Write(string key, string val)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            var lines = File.Exists(Path) ? File.ReadAllLines(Path).Where(l => !l.StartsWith(key + "=")).ToList() : [];
            lines.Add(key + "=" + val);
            File.WriteAllLines(Path, lines);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

/// <summary>The app's settings.txt in the data folder.</summary>
public static class Settings
{
    static SettingsFile File => new(AppData.SettingsPath);
    public static string Read(string key, string def) => File.Read(key, def);
    public static void Write(string key, string val) => File.Write(key, val);
}
