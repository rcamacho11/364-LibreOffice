using System.Globalization;
using System.Text.RegularExpressions;
using LOHome.Core;

namespace LOHome.Tests;

/// <summary>Lang is global, so every test that sets it runs in this one collection, one at a time.</summary>
[CollectionDefinition("Lang", DisableParallelization = true)]
public class LangCollection { }

[Collection("Lang")]
public class LangTests : IDisposable
{
    public void Dispose() => Lang.Set("en", "en");

    [Theory]
    [InlineData("", "es-MX", new[] { "en-US", "es" }, "es")]      // follows the system; Spanish installed
    [InlineData("", "es-ES", new[] { "en-US" }, "en")]            // Spanish not installed in LibreOffice
    [InlineData("es", "en-US", new[] { "en-US", "es" }, "es")]    // chosen in LibreOffice
    [InlineData("en-US", "es-MX", new[] { "en-US", "es" }, "en")] // LibreOffice set to English wins over the system
    [InlineData("", "fr-FR", new[] { "en-US", "fr" }, "en")]      // only Spanish is translated
    [InlineData("es-MX", "en-US", new[] { "es" }, "es")]          // regional variant matches by primary language
    public void Detect_follows_libreoffice_then_the_system(string loUi, string sys, string[] installed, string expected) =>
        Assert.Equal(expected, Lang.Detect(loUi, sys, installed));

    [Fact]
    public void T_translates_only_in_spanish()
    {
        Lang.Set("en", "en");
        Assert.Equal("My files", Lang.T("My files"));
        Lang.Set("es", "es");
        Assert.Equal("Mis archivos", Lang.T("My files"));
        Assert.Equal("Configuración", Lang.T("Settings"));
        Assert.Equal("Not in the table", Lang.T("Not in the table"));
    }

    [Fact]
    public void Set_picks_a_matching_culture_for_dates()
    {
        Lang.Set("es", "es");
        Assert.StartsWith("es", Lang.Culture.Name);
        Lang.Set("en", "en");
        Assert.Equal("en-US", Lang.Culture.Name);
    }

    [Fact]
    public void Forced_language_overrides_detection()
    {
        Lang.Set("en", forced: "es");
        Assert.Equal("es", Lang.Code);
        Lang.Set("es", forced: "xx");   // anything else is ignored
        Assert.Equal("es", Lang.Code);
    }

    [Fact]
    public void Spanish_table_is_complete_and_keeps_placeholders()
    {
        Assert.Equal(139, Lang.Spanish.Count);   // the WPF app's table, entry for entry
        foreach (var (en, es) in Lang.Spanish)
        {
            Assert.False(string.IsNullOrWhiteSpace(es), en);
            var want = Regex.Matches(en, @"\{\d\}").Select(m => m.Value).Order();
            var got = Regex.Matches(es, @"\{\d\}").Select(m => m.Value).Order();
            Assert.Equal(want, got);
            Assert.Equal(en.EndsWith(' '), es.EndsWith(' '));   // "Today, " and the like are joined to more text
        }
    }

    [Fact]
    public void Extra_spanish_strings_keep_placeholders_and_dont_repeat_the_wpf_table()
    {
        foreach (var (en, es) in Lang.SpanishExtra)
        {
            Assert.False(Lang.Spanish.ContainsKey(en), en);
            Assert.Equal(Regex.Matches(en, @"\{\d\}").Select(m => m.Value).Order(), Regex.Matches(es, @"\{\d\}").Select(m => m.Value).Order());
            Assert.Equal(en.EndsWith(' '), es.EndsWith(' '));
            Assert.Equal(en.StartsWith(' '), es.StartsWith(' '));
        }
        Lang.Set("es", "es");
        Assert.Equal("Se movió a la Papelera:", Lang.T("Moved to the Trash:"));
    }

    [Fact]
    public void Name_gives_the_language_in_its_own_words()
    {
        Assert.StartsWith("Español", Lang.Name("es"));
        Assert.StartsWith("English", Lang.Name("en-US"));
    }
}

[Collection("Lang")]
public class FormatTests : IDisposable
{
    static readonly CultureInfo En = new("en-US"), Es = new("es-MX");
    static readonly DateTime Now = new(2026, 12, 13, 15, 0, 0);   // a Sunday

    public void Dispose() => Lang.Set("en", "en");

    [Fact]
    public void Friendly_in_english()
    {
        Lang.Set("en", "en");
        Assert.Equal("Today, 9:41 AM", Format.Friendly(new DateTime(2026, 12, 13, 9, 41, 0), Now, En));   // a plain space before AM on every OS
        Assert.StartsWith("Yesterday, ", Format.Friendly(new DateTime(2026, 12, 12, 23, 0, 0), Now, En));
        Assert.Equal("Wednesday", Format.Friendly(new DateTime(2026, 12, 9, 8, 0, 0), Now, En));
        Assert.Equal("November 2", Format.Friendly(new DateTime(2026, 11, 2), Now, En));
        Assert.Equal("3/4/2025", Format.Friendly(new DateTime(2025, 3, 4), Now, En));
    }

    [Fact]
    public void Friendly_in_spanish_capitalizes_weekdays()
    {
        Lang.Set("es", "es");
        Assert.StartsWith("Hoy, ", Format.Friendly(new DateTime(2026, 12, 13, 9, 0, 0), Now, Es));
        Assert.StartsWith("Ayer, ", Format.Friendly(new DateTime(2026, 12, 12, 9, 0, 0), Now, Es));
        Assert.Equal("Miércoles", Format.Friendly(new DateTime(2026, 12, 9, 8, 0, 0), Now, Es));
    }

    [Theory]
    [InlineData(0, "Good morning")]
    [InlineData(11, "Good morning")]
    [InlineData(12, "Good afternoon")]
    [InlineData(17, "Good afternoon")]
    [InlineData(18, "Good evening")]
    public void Greeting_by_time_of_day(int hour, string expected) =>
        Assert.Equal(expected, Format.Greeting(new DateTime(2026, 1, 1, hour, 0, 0)));
}
