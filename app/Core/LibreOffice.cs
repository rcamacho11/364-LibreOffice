using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace LOHome.Core;

/// <summary>
/// Reads LibreOffice's user profile (registrymodifications.xcu): the recent-documents list (PickList),
/// the UI language and AutoSave. LibreOffice may be writing the file, so it is opened for shared reading.
/// </summary>
public sealed partial class LoProfile(string registryFile)
{
    /// <summary>registrymodifications.xcu inside a profile folder such as ~/Library/Application Support/LibreOffice/4.</summary>
    public static LoProfile InProfileDir(string profileDir) => new(Path.Combine(profileDir, "user", "registrymodifications.xcu"));

    public string RegistryFile { get; } = registryFile;

    string? ReadAll()
    {
        try
        {
            if (!File.Exists(RegistryFile)) return null;
            using var fs = new FileStream(RegistryFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var sr = new StreamReader(fs);
            return sr.ReadToEnd();
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>A user setting's value, or null when LibreOffice uses its default.</summary>
    public string? Setting(string path, string prop)
    {
        var txt = ReadAll();
        if (txt == null) return null;
        var m = Regex.Match(txt, "oor:path=\"" + Regex.Escape(path) + "\"><prop oor:name=\"" + Regex.Escape(prop) + "\"[^>]*><value>([^<]*)</value>");
        return m.Success ? m.Groups[1].Value : null;
    }

    /// <summary>LibreOffice's UI language ("es", "en-US"), or "" when it follows the system.</summary>
    public string UiLocale() => Setting("/org.openoffice.Office.Linguistic/General", "UILocale") ?? "";

    /// <summary>Whether AutoSave is on (LibreOffice's default is on), and how often.</summary>
    public bool AutoSaveOn(out int minutes)
    {
        minutes = 1;
        if (int.TryParse(Setting("/org.openoffice.Office.Recovery/AutoSave", "TimeIntervall"), out var m)) minutes = m;
        var on = Setting("/org.openoffice.Office.Recovery/AutoSave", "UserAutoSaveEnabled");
        return on == null || on == "true";
    }

    /// <summary>The local paths in LibreOffice's recent-documents list, in the file's order.</summary>
    public List<string> PickList()
    {
        var res = new List<string>();
        var txt = ReadAll();
        if (txt == null) return res;
        foreach (Match m in PickListItem().Matches(txt))
        {
            try
            {
                var uri = new Uri(WebUtility.HtmlDecode(m.Groups[1].Value));
                if (uri.IsFile) res.Add(uri.LocalPath);
            }
            catch (UriFormatException) { }
        }
        return res;
    }

    [GeneratedRegex(@"HistoryInfo\['PickList'\]/ItemList""><node oor:name=""([^""]+)""")]
    private static partial Regex PickListItem();
}

public static class LibreOffice
{
    /// <summary>
    /// Languages installed in LibreOffice ("en-US", "es"), from its Langpack-*.xcd files.
    /// Windows and Linux keep them in &lt;install&gt;/share/registry, macOS in LibreOffice.app/Contents/Resources/registry.
    /// </summary>
    public static string[] InstalledLangs(string? soffice)
    {
        try
        {
            if (string.IsNullOrEmpty(soffice)) return ["en-US"];
            var real = File.ResolveLinkTarget(soffice, true)?.FullName ?? soffice;   // /usr/bin/soffice is a link on Linux
            var root = Path.GetDirectoryName(Path.GetDirectoryName(real));
            if (root == null) return ["en-US"];
            foreach (var reg in new[] { Path.Combine(root, "share", "registry"), Path.Combine(root, "Resources", "registry") })
                if (Directory.Exists(reg))
                    return Directory.GetFiles(reg, "Langpack-*.xcd").Select(f => Path.GetFileNameWithoutExtension(f)[9..]).ToArray();
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return ["en-US"];
    }

    /// <summary>
    /// Starts LibreOffice: "--writer" (and the like) for a new file, or a file path to open it.
    /// Throws if soffice is missing or can't start; the caller shows "Could not start LibreOffice".
    /// </summary>
    public static void Start(string? soffice, params string[] args)
    {
        if (string.IsNullOrEmpty(soffice) || !File.Exists(soffice))
            throw new FileNotFoundException("LibreOffice was not found.", soffice ?? "soffice");
        var psi = new System.Diagnostics.ProcessStartInfo(soffice) { UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        System.Diagnostics.Process.Start(psi)?.Dispose();
    }

    /// <summary>True while LibreOffice has the file open: it keeps a ".~lock.&lt;name&gt;#" file next to it.</summary>
    public static bool IsOpen(string path) =>
        File.Exists(Path.Combine(Path.GetDirectoryName(path) ?? "", ".~lock." + Path.GetFileName(path) + "#"));
}
