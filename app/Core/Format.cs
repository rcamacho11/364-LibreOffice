using System;
using System.Globalization;

namespace LOHome.Core;

public static class Format
{
    /// <summary>The Modified column: "Today, 9:41 AM", "Yesterday, …", a weekday within a week, else a date.</summary>
    public static string Friendly(DateTime t) => Friendly(t, DateTime.Now, Lang.Culture);

    public static string Friendly(DateTime t, DateTime now, CultureInfo ci)
    {
        if (t.Date == now.Date) return Lang.T("Today, ") + Time(t, ci);
        if (t.Date == now.Date.AddDays(-1)) return Lang.T("Yesterday, ") + Time(t, ci);
        if ((now - t).TotalDays < 7) { var s = t.ToString("dddd", ci); return char.ToUpper(s[0], ci) + s[1..]; }
        return t.ToString(t.Year == now.Year ? "M" : "d", ci);
    }

    /// <summary>
    /// Short time ("7:05 PM"). Newer ICU (macOS, Linux) puts a narrow no-break space (U+202F) before AM/PM;
    /// the bundled font has no glyph for it, so it would show as "7:05PM". Windows uses a plain space.
    /// </summary>
    static string Time(DateTime t, CultureInfo ci) => t.ToString("t", ci).Replace('\u202F', ' ');

    /// <summary>The greeting at the top of the home page, by time of day (English; translate with Lang.T).</summary>
    public static string Greeting(DateTime now) =>
        now.Hour < 12 ? "Good morning" : now.Hour < 18 ? "Good afternoon" : "Good evening";
}
