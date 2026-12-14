using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using LOHome.Core;
using LOHome.Platform;
using LOHome.Views;

namespace LOHome;

public partial class App : Application
{
    /// <summary>Updates of 364 LibreOffice, shared by every window; null in tests, demo mode and snapshots.</summary>
    public static Updater? Updater { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        // "system" (default) follows the OS and switches live; "light" and "dark" are fixed.
        // LOHOME_TEST_THEME (testing only) takes a screenshot in a given theme without changing settings.txt.
        var theme = System.Environment.GetEnvironmentVariable("LOHOME_TEST_THEME") ?? Settings.Read("theme", "system");
        RequestedThemeVariant = theme switch
        {
            "dark" => ThemeVariant.Dark,
            "light" => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };
        (bool Ok, string Version)? lastUpdate = null;
        if (!AppUpdate.Disabled)
        {
            var http = new System.Lazy<System.Net.Http.HttpClient>(AppUpdate.NewClient);
            Updater = new Updater(Os.Current, new SettingsFile(AppData.SettingsPath), System.IO.Path.Combine(AppData.Dir, "update"), () => http.Value);
            lastUpdate = Updater.Start(System.DateTime.Now);
        }
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var w = new MainWindow();
            desktop.MainWindow = w;
            // Only when the app really quits: a language change replaces the window without quitting.
            desktop.Exit += (_, _) => Updater?.InstallOnExit();
            if (lastUpdate is { } r)
                w.Opened += (_, _) => w.Toast(r.Ok
                    ? string.Format(Lang.T("364 LibreOffice was updated to {0}."), r.Version)
                    : Lang.T("The 364 LibreOffice update couldn't be installed. You can try again from Settings."));
        }
        base.OnFrameworkInitializationCompleted();
    }
}
