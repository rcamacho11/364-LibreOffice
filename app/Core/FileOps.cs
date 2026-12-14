using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace LOHome.Core;

/// <summary>
/// The file menu's work without any UI (WPF: RenameFile, CopyFile, ExportPdf). Every method throws IOException
/// or UnauthorizedAccessException on failure; the window shows the message in a themed dialog.
/// </summary>
public static class FileOps
{
    /// <summary>Characters no file name may hold on any of the three OSes (the WPF app's message lists these).</summary>
    static readonly char[] Invalid = ['\\', '/', ':', '*', '?', '"', '<', '>', '|', '\0'];

    public enum RenameCheck { Ok, Unchanged, BadName, Exists }

    /// <summary>
    /// Works out the new path for a rename: keeps the extension when it is left off, refuses names that are empty or
    /// hold \ / : * ? " &lt; &gt; |, and refuses to overwrite another file. A change of case only is allowed.
    /// </summary>
    public static RenameCheck CheckRename(string path, string newName, out string target)
    {
        target = path;
        newName = newName.Trim();
        if (newName.Length == 0 || newName.IndexOfAny(Invalid) >= 0 || newName is "." or "..") return RenameCheck.BadName;
        var ext = Path.GetExtension(path);
        if (!newName.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) newName += ext;
        target = Path.Combine(Path.GetDirectoryName(path) ?? "", newName);
        if (target.Equals(path, StringComparison.Ordinal)) return RenameCheck.Unchanged;
        bool sameFile = target.Equals(path, Paths.Comparison);   // "report" -> "Report" on a case-insensitive disk
        if (!sameFile && (File.Exists(target) || Directory.Exists(target))) return RenameCheck.Exists;
        return RenameCheck.Ok;
    }

    /// <summary>Renames a file (a change of case works on case-insensitive disks too).</summary>
    public static void Rename(string path, string target)
    {
        if (target.Equals(path, Paths.Comparison) && !target.Equals(path, StringComparison.Ordinal))
        {
            var tmp = path + ".lohome-rename";
            File.Move(path, tmp);
            File.Move(tmp, target);
        }
        else File.Move(path, target);
    }

    /// <summary>"Report - Copy.docx", then "Report - Copy (2).docx" and so on: the first name not taken.</summary>
    public static string CopyName(string path, string copySuffix)
    {
        string dir = Path.GetDirectoryName(path) ?? "", b = Path.GetFileNameWithoutExtension(path), ext = Path.GetExtension(path);
        var target = Path.Combine(dir, b + copySuffix + ext);
        for (int i = 2; File.Exists(target); i++) target = Path.Combine(dir, b + copySuffix + " (" + i + ")" + ext);
        return target;
    }

    /// <summary>Makes a copy next to the file and returns its path.</summary>
    public static string Copy(string path, string copySuffix)
    {
        var target = CopyName(path, copySuffix);
        File.Copy(path, target);
        return target;
    }

    /// <summary>Where "Save a copy as PDF" writes: the same folder and name, with .pdf.</summary>
    public static string PdfPath(string path) => Path.Combine(Path.GetDirectoryName(path) ?? "", Path.GetFileNameWithoutExtension(path) + ".pdf");

    /// <summary>
    /// soffice's arguments for a headless PDF export. A separate, private LibreOffice profile lets this work
    /// even while LibreOffice is open (the WPF app's trick).
    /// </summary>
    public static string[] PdfArgs(string path, string profileDir) =>
        ["--headless", "--norestore", "-env:UserInstallation=" + new Uri(profileDir).AbsoluteUri,
         "--convert-to", "pdf", "--outdir", Path.GetDirectoryName(path) ?? "", path];

    /// <summary>Exports a PDF next to the file, off the UI thread. True if a new PDF was written within 3 minutes.</summary>
    public static Task<bool> ExportPdfAsync(string soffice, string path, string profileDir) => Task.Run(() =>
    {
        var pdf = PdfPath(path);
        try
        {
            var before = File.Exists(pdf) ? File.GetLastWriteTimeUtc(pdf) : DateTime.MinValue;
            var psi = new ProcessStartInfo(soffice) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in PdfArgs(path, profileDir)) psi.ArgumentList.Add(a);
            using var p = Process.Start(psi);
            if (p == null) return false;
            _ = p.StandardOutput.ReadToEndAsync(); _ = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(TimeSpan.FromMinutes(3))) { try { p.Kill(true); } catch (InvalidOperationException) { } return false; }
            return File.Exists(pdf) && File.GetLastWriteTimeUtc(pdf) > before;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { return false; }
    });

    /// <summary>The characters <see cref="CheckRename"/> refuses, for the error message.</summary>
    public static string InvalidList => string.Join(" ", Invalid.Where(c => c != '\0'));
}
