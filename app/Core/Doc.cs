using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LOHome.Core;

/// <summary>A file in the lists: where it is, when it was changed and when it was last opened.</summary>
public sealed class Doc
{
    public required string Path { get; init; }
    public DateTime Modified { get; set; }
    public DateTime Opened { get; set; }
    public bool Pinned { get; set; }

    public string Name => System.IO.Path.GetFileName(Path);
    public string Folder => System.IO.Path.GetDirectoryName(Path) ?? "";
    public string Ext => System.IO.Path.GetExtension(Path).ToLowerInvariant();
    public DocKind? Kind => DocKind.Of(Ext);
}

/// <summary>The four LibreOffice apps with their file types (the WPF app's Cat, without the UI parts).</summary>
public sealed class DocKind
{
    public required string Key { get; init; }
    /// <summary>English page title; translate with Lang.T.</summary>
    public required string Title { get; init; }
    /// <summary>soffice argument that starts a new file of this kind.</summary>
    public required string Arg { get; init; }
    /// <summary>English label of the + button; translate with Lang.T.</summary>
    public required string NewLabel { get; init; }
    public required string[] Exts { get; init; }

    public static readonly DocKind Writer = new() { Key = "writer", Title = "Documents", Arg = "--writer", NewLabel = "New document", Exts = [".docx", ".doc", ".odt", ".rtf", ".txt"] };
    public static readonly DocKind Calc = new() { Key = "calc", Title = "Workbooks", Arg = "--calc", NewLabel = "New workbook", Exts = [".xlsx", ".xls", ".xlsm", ".ods", ".csv"] };
    public static readonly DocKind Impress = new() { Key = "impress", Title = "Presentations", Arg = "--impress", NewLabel = "New presentation", Exts = [".pptx", ".ppt", ".odp"] };
    public static readonly DocKind Draw = new() { Key = "draw", Title = "Drawings", Arg = "--draw", NewLabel = "New drawing", Exts = [".odg"] };

    public static readonly DocKind[] All = [Writer, Calc, Impress, Draw];

    /// <summary>Every file type the app lists: the four apps' types plus PDF.</summary>
    public static readonly HashSet<string> DocExts = new(All.SelectMany(k => k.Exts).Append(".pdf"), StringComparer.OrdinalIgnoreCase);

    /// <summary>The kind for a file extension (".docx"), or null for PDF and unknown types.</summary>
    public static DocKind? Of(string ext) => All.FirstOrDefault(k => k.Exts.Contains(ext, StringComparer.OrdinalIgnoreCase));

    public static DocKind? ByKey(string key) => All.FirstOrDefault(k => k.Key == key);
}

/// <summary>Path comparison that matches the file system: case-insensitive on Windows and macOS, exact on Linux.</summary>
public static class Paths
{
    public static readonly StringComparer Comparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    public static readonly StringComparison Comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>A file's folder for the Location column: relative to the home folder, with " » " between folders.</summary>
    public static string ShortFolder(string folder, string home)
    {
        home = home.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (home.Length > 0 && folder.StartsWith(home, Comparison)
            && (folder.Length == home.Length || folder[home.Length] is '/' or '\\'))
        {
            var rest = folder[home.Length..].Trim('/', '\\');
            return rest.Length == 0 ? "~" : string.Join(" » ", rest.Split('/', '\\'));
        }
        return folder;
    }
}
