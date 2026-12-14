using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace LOHome.Core;

/// <summary>The Windows updater's log ("yyyy-MM-dd HH:mm  message" per line): the settings page's "Last check" line.</summary>
public static class UpdateLog
{
    /// <summary>"Last check: Today, 9:41 AM  ·  You have the latest version." (WPF: RefreshUpdateStatus), translated.</summary>
    public static string Status(string? logPath)
    {
        string? last = null;
        try
        {
            if (logPath != null && File.Exists(logPath))
                last = File.ReadAllLines(logPath).LastOrDefault(l => l.Trim().Length > 0);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return Status(last, Format.Friendly);
    }

    public static string Status(string? lastLine, Func<DateTime, string> friendly)
    {
        if (lastLine == null) return Lang.T("Last check: ") + Lang.T("not yet run.");
        string when = lastLine.Length > 16 ? lastLine[..16] : lastLine;
        string msg = lastLine.Length > 18 ? lastLine[18..].Trim() : "";
        if (DateTime.TryParseExact(when, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) when = friendly(dt);
        return Lang.T("Last check: ") + when + "  ·  " + Lang.T(msg);
    }
}
