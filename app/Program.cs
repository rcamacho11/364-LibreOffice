using System;
using Avalonia;
using Avalonia.Media;
using LOHome.Core;
using LOHome.Platform;

namespace LOHome;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        Os.Current = Os.Detect();
        AppData.Init(Os.Current);
        Lang.Init(LoProfile.InProfileDir(Os.Current.ProfileDir), Os.Current.FindSoffice());
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Also used by the XAML previewer.
    public static AppBuilder BuildAvaloniaApp()
    {
        var builder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new FontManagerOptions { DefaultFamilyName = (Os.Current ?? Os.Detect()).UiFont })
            .LogToTrace();
        // LOHOME_TEST_SNAPSHOT: draw menus inside the window, so the PNG shows them (LOHOME_TEST_MENU).
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LOHOME_TEST_SNAPSHOT")))
            builder = builder.With(new AvaloniaNativePlatformOptions { OverlayPopups = true })
                             .With(new Win32PlatformOptions { OverlayPopups = true })
                             .With(new X11PlatformOptions { OverlayPopups = true });
        return builder;
    }
}
