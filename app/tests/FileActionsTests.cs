using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LOHome.Core;
using LOHome.Views;

namespace LOHome.Tests;

/// <summary>The file menu and its actions, on the real window with the sample files, a fake OS layer and scripted dialogs.</summary>
[Collection("Lang")]
public sealed class FileActionsTests : IDisposable
{
    static readonly DateTime Day = DateTime.Today.AddHours(19).AddMinutes(5);
    static readonly string[] Demo = ["Budget 2027.xlsx", "Cover letter.docx", "Meeting notes.docx", "Project kickoff.pptx", "Quarterly report.docx", "Sales by region.xlsx", "Training plan.pptx"];

    readonly TempDir t = new();
    readonly List<string> launched = [];
    readonly FakeDialogs dialogs = new();
    FakePlatform os = new();
    Pins? pins;
    MainWindow? window;

    public FileActionsTests()
    {
        Lang.Set("en", "en");
        for (int i = 0; i < Demo.Length; i++) t.File("demo/" + Demo[i], Day.AddHours(-3 * i));
    }

    MainWindow W => window ?? throw new InvalidOperationException("call Open first");

    MainWindow Open(string osName = "Windows", string? soffice = null)
    {
        os = new FakePlatform(osName);
        pins = new Pins(t["pinned.txt"]).Load();
        window = new MainWindow(new WindowDeps
        {
            Pins = pins, Sources = new FileSources { Roots = [t["demo"]], Demo = true }, Args = ["x", "--show=writer"],
            Start = launched.Add, CacheFile = t["cache.tsv"], DataDir = t["data"], Platform = os, Dialogs = _ => dialogs, Soffice = soffice,
        });
        window.Show();
        WaitFor(() => Rows().Count == 3);
        return window;
    }

    public void Dispose()
    {
        window?.Close();
        t.Dispose();
    }

    static void Pump() => Dispatcher.UIThread.RunJobs();

    static void WaitFor(Func<bool> done, int ms = 5000)
    {
        for (int i = 0; i < ms / 10 && !done(); i++) { Thread.Sleep(10); Pump(); }
        Assert.True(done(), "timed out");
    }

    StackPanel List => W.FindControl<CategoryPage>("Category")!.FindControl<StackPanel>("ListHost")!;
    List<string> Rows() => List.Children.OfType<Border>().Select(r => ((Doc)r.Tag!).Name).ToList();
    Border Row(string name) => List.Children.OfType<Border>().Single(r => ((Doc)r.Tag!).Name == name);

    void Click(Control c, MouseButton button = MouseButton.Left)
    {
        Pump();
        var center = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), W) ?? throw new InvalidOperationException("not on screen");
        W.MouseMove(center);
        W.MouseDown(center, button);
        W.MouseUp(center, button);
        Pump();
    }

    /// <summary>Opens a file's menu with its "..." button.</summary>
    List<Control> Menu(string name)
    {
        var row = Row(name);
        W.MouseMove(row.TranslatePoint(new Point(10, 10), W)!.Value);
        Pump();
        Click(((Grid)row.Child!).Children.OfType<Border>().Single(b => b.Classes.Contains("more")));
        Assert.NotNull(W.OpenMenu);
        return W.OpenMenu!.Items.Cast<Control>().ToList();
    }

    static List<string> Labels(List<Control> items) =>
        items.Select(c => c is MenuItem m ? (string)m.Header! : "—").ToList();

    void Choose(string file, string item)
    {
        var mi = Menu(file).OfType<MenuItem>().Single(m => (string)m.Header! == item);
        mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        W.OpenMenu?.Close();
        Pump();
    }

    [AvaloniaFact]
    public void Menu_matches_the_wpf_menu_on_windows()
    {
        Open("Windows");
        Assert.Equal(["Open", "Share", "—", "Rename", "Make a copy", "Save a copy as PDF", "Delete", "—", "Pin to list", "Open file location", "Copy path", "Properties"],
            Labels(Menu("Cover letter.docx")));
        // Under the "..." button, right-aligned to it, and the row stays highlighted while it is open.
        Assert.Equal(PlacementMode.BottomEdgeAlignedRight, W.OpenMenu!.Placement);
        Assert.Contains("menu-open", Row("Cover letter.docx").Classes);
        W.OpenMenu.Close();
        Pump();
        Assert.DoesNotContain("menu-open", Row("Cover letter.docx").Classes);
    }

    [AvaloniaFact]
    public void Menu_uses_each_os_words_and_leaves_out_what_it_lacks()
    {
        Open("macOS");
        Assert.Equal(["Open", "—", "Rename", "Make a copy", "Save a copy as PDF", "Delete", "—", "Pin to list", "Show in Finder", "Copy path", "Get Info"],
            Labels(Menu("Cover letter.docx")));
        W.Close();
        Open("Linux");
        Assert.Equal(["Open", "—", "Rename", "Make a copy", "Save a copy as PDF", "Delete", "—", "Pin to list", "Open file location", "Copy path"],
            Labels(Menu("Cover letter.docx")));
    }

    [AvaloniaFact]
    public void A_quick_second_click_on_more_still_opens_the_menu()
    {
        Open();
        Menu("Cover letter.docx");
        W.OpenMenu!.Close();
        Pump();
        Assert.NotNull(Menu("Cover letter.docx").FirstOrDefault());   // the same spot again: a DoubleTapped
    }

    [AvaloniaFact]
    public void Right_click_opens_the_menu_at_the_pointer()
    {
        Open();
        Click(Row("Meeting notes.docx"), MouseButton.Right);
        Assert.NotNull(W.OpenMenu);
        Assert.Equal(PlacementMode.Pointer, W.OpenMenu!.Placement);
        Assert.Empty(launched);   // a right-click doesn't open the file
    }

    [AvaloniaFact]
    public void A_pdf_has_no_save_as_pdf_and_a_pinned_file_offers_unpin()
    {
        Open();
        pins!.Toggle(t["demo/Cover letter.docx"]);
        var w = W;   // reopen so the pin shows
        w.Close();
        Open();
        var labels = Labels(Menu("Cover letter.docx"));
        Assert.Contains("Unpin", labels);
        Assert.DoesNotContain("Pin to list", labels);
        Assert.DoesNotContain("Save a copy as PDF", FileItemsFor(".pdf"));
        Assert.Contains("Save a copy as PDF", FileItemsFor(".odt"));
    }

    List<string> FileItemsFor(string ext) =>
        Labels(W.FileMenuItems(new Doc { Path = t["demo/x" + ext] }));

    [AvaloniaFact]
    public void Rename_keeps_the_extension_and_the_pin_and_updates_the_list()
    {
        Open();
        pins!.Toggle(t["demo/Cover letter.docx"]);
        dialogs.PromptAnswer = "Cover note";
        Choose("Cover letter.docx", "Rename");
        Assert.Equal("prompt: Rename | New name: | Cover letter", dialogs.Shown.Single());
        Assert.True(File.Exists(t["demo/Cover note.docx"]));
        Assert.False(File.Exists(t["demo/Cover letter.docx"]));
        Assert.True(pins.Contains(t["demo/Cover note.docx"]));
        Assert.Equal("Renamed to Cover note.docx", W.ToastText);
        WaitFor(() => Rows().Contains("Cover note.docx"));
        Assert.DoesNotContain("Cover letter.docx", Rows());
    }

    [AvaloniaFact]
    public void Rename_refuses_bad_names_existing_names_and_open_files()
    {
        Open();
        dialogs.PromptAnswer = "a/b";
        Choose("Cover letter.docx", "Rename");
        Assert.Equal("alert: A file name can't be empty or contain any of these characters:  \\ / : * ? \" < > |", dialogs.Shown.Last());

        dialogs.PromptAnswer = "Meeting notes";
        Choose("Cover letter.docx", "Rename");
        Assert.Equal("alert: There's already a file with that name in this folder.", dialogs.Shown.Last());

        dialogs.PromptAnswer = null;   // Cancel
        Choose("Cover letter.docx", "Rename");
        Assert.StartsWith("prompt:", dialogs.Shown.Last());

        t.File("demo/.~lock.Cover letter.docx#");   // LibreOffice has it open
        dialogs.Shown.Clear();
        Choose("Cover letter.docx", "Rename");
        Assert.Equal(["alert: This file is open in LibreOffice. Close it first, then try again."], dialogs.Shown);
        Assert.True(File.Exists(t["demo/Cover letter.docx"]));
    }

    [AvaloniaFact]
    public void Make_a_copy_numbers_further_copies()
    {
        Open();
        Choose("Cover letter.docx", "Make a copy");
        Assert.Equal("Copy created: Cover letter - Copy.docx", W.ToastText);
        Choose("Cover letter.docx", "Make a copy");
        Assert.Equal("Copy created: Cover letter - Copy (2).docx", W.ToastText);
        WaitFor(() => Rows().Count == 5);
    }

    [AvaloniaFact]
    public void Delete_asks_first_moves_to_the_recycle_bin_and_drops_the_pin()
    {
        Open("Windows");
        pins!.Toggle(t["demo/Meeting notes.docx"]);
        dialogs.ConfirmAnswer = false;
        Choose("Meeting notes.docx", "Delete");
        Assert.Equal("confirm: Delete this file? | \"Meeting notes.docx\" will be moved to the Recycle Bin. You can restore it from there later. | Delete (danger)", dialogs.Shown.Single());
        Assert.True(File.Exists(t["demo/Meeting notes.docx"]));
        Assert.Empty(os.Calls);

        dialogs.ConfirmAnswer = true;
        Choose("Meeting notes.docx", "Delete");
        Assert.Equal(["trash Meeting notes.docx"], os.Calls);
        Assert.False(pins.Contains(t["demo/Meeting notes.docx"]));
        Assert.Equal("Moved to the Recycle Bin: Meeting notes.docx", W.ToastText);
        WaitFor(() => Rows().Count == 2);
    }

    [AvaloniaFact]
    public void Delete_says_trash_on_macos_and_shows_errors()
    {
        Open("macOS");
        os.TrashError = "The volume has no Trash.";
        Choose("Quarterly report.docx", "Delete");
        Assert.Equal("confirm: Delete this file? | \"Quarterly report.docx\" will be moved to the Trash. You can restore it from there later. | Delete (danger)", dialogs.Shown[0]);
        Assert.Equal("alert: Couldn't delete the file:\nThe volume has no Trash.", dialogs.Shown[1]);

        os.TrashError = null;
        Choose("Quarterly report.docx", "Delete");
        Assert.Equal("Moved to the Trash: Quarterly report.docx", W.ToastText);
    }

    [AvaloniaFact]
    public void Delete_refuses_a_file_open_in_libreoffice()
    {
        Open();
        t.File("demo/.~lock.Cover letter.docx#");
        Choose("Cover letter.docx", "Delete");
        Assert.Equal(["alert: This file is open in LibreOffice. Close it first, then try again."], dialogs.Shown);
        Assert.Empty(os.Calls);
    }

    /// <summary>A stand-in soffice that writes "&lt;name&gt;.pdf" into --outdir, as --convert-to pdf does.</summary>
    string FakeSoffice()
    {
        var p = t.File("bin/soffice", content: """
            #!/bin/sh
            out=""; last=""
            while [ $# -gt 0 ]; do
              case "$1" in --outdir) out="$2"; shift ;; esac
              last="$1"; shift
            done
            b=$(basename "$last"); echo "%PDF" > "$out/${b%.*}.pdf"
            """.Replace("\r", ""));
        File.SetUnixFileMode(p, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return p;
    }

    [AvaloniaFact]
    public async Task Save_a_copy_as_pdf_runs_soffice_headless_and_asks_before_replacing()
    {
        if (OperatingSystem.IsWindows()) Assert.Skip("uses a shell script as soffice");
        Open(soffice: FakeSoffice());
        Choose("Cover letter.docx", "Save a copy as PDF");
        Assert.Equal("Saving a PDF copy...", W.ToastText);
        await W.Pending;
        Pump();
        Assert.True(File.Exists(t["demo/Cover letter.pdf"]));
        Assert.Equal("PDF saved: Cover letter.pdf", W.ToastText);
        Assert.Empty(dialogs.Shown);

        dialogs.ConfirmAnswer = false;
        File.SetLastWriteTimeUtc(t["demo/Cover letter.pdf"], DateTime.UtcNow.AddDays(-1));
        Choose("Cover letter.docx", "Save a copy as PDF");
        Assert.Equal("confirm: Replace the existing PDF? | \"Cover letter.pdf\" already exists. Replace it? | Replace", dialogs.Shown.Single());
        Assert.True(File.GetLastWriteTimeUtc(t["demo/Cover letter.pdf"]) < DateTime.UtcNow.AddHours(-1));   // left alone
    }

    [AvaloniaFact]
    public void Save_as_pdf_without_libreoffice_says_so()
    {
        Open(soffice: null);
        Choose("Cover letter.docx", "Save a copy as PDF");
        Assert.StartsWith("alert: Could not start LibreOffice:", dialogs.Shown.Single());
    }

    [AvaloniaFact]
    public async Task Share_location_and_properties_go_to_the_os()
    {
        Open("Windows");
        Choose("Cover letter.docx", "Share");
        Choose("Cover letter.docx", "Open file location");
        Choose("Cover letter.docx", "Properties");
        await W.Pending;
        Assert.Equal(["share Cover letter.docx", "reveal Cover letter.docx", "properties Cover letter.docx"], os.Calls);

        os.ShareWorks = false;
        Choose("Cover letter.docx", "Share");
        Assert.Equal("Sharing isn't available for this file.", W.ToastText);
    }

    [AvaloniaFact]
    public async Task Copy_path_puts_the_path_on_the_clipboard()
    {
        Open();
        Choose("Cover letter.docx", "Copy path");
        Assert.Equal("Path copied.", W.ToastText);
        Assert.Equal(t["demo/Cover letter.docx"], await W.Clipboard!.TryGetTextAsync());
    }

    [AvaloniaFact]
    public void Open_and_pin_from_the_menu()
    {
        Open();
        Choose("Cover letter.docx", "Open");
        Assert.Equal([t["demo/Cover letter.docx"]], launched);
        Choose("Cover letter.docx", "Pin to list");
        Assert.True(pins!.Contains(t["demo/Cover letter.docx"]));
    }

    [AvaloniaFact]
    public void Spanish_menu_and_messages()
    {
        Lang.Set("es", "es");
        Open("Windows");
        Assert.Equal(["Abrir", "Compartir", "—", "Cambiar nombre", "Crear una copia", "Guardar una copia como PDF", "Eliminar", "—", "Anclar a la lista", "Abrir ubicación del archivo", "Copiar ruta", "Propiedades"],
            Labels(Menu("Cover letter.docx")));
        W.OpenMenu!.Close();
        Choose("Cover letter.docx", "Crear una copia");
        Assert.Equal("Copia creada: Cover letter - copia.docx", W.ToastText);
    }
}

