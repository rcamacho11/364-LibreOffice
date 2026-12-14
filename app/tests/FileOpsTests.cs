using LOHome.Core;
using LOHome.Platform;

namespace LOHome.Tests;

[Collection("Lang")]
public sealed class FileOpsTests : IDisposable
{
    readonly TempDir t = new();
    public void Dispose() => t.Dispose();

    [Theory]
    [InlineData("Report", FileOps.RenameCheck.Ok, "Report.docx")]
    [InlineData("  Report.docx ", FileOps.RenameCheck.Ok, "Report.docx")]
    [InlineData("Report.DOCX", FileOps.RenameCheck.Ok, "Report.DOCX")]
    [InlineData("Old", FileOps.RenameCheck.Unchanged, "Old.docx")]
    [InlineData("", FileOps.RenameCheck.BadName, null)]
    [InlineData("a:b", FileOps.RenameCheck.BadName, null)]
    [InlineData("a*b", FileOps.RenameCheck.BadName, null)]
    [InlineData("..", FileOps.RenameCheck.BadName, null)]
    [InlineData("Taken", FileOps.RenameCheck.Exists, "Taken.docx")]
    public void CheckRename(string name, FileOps.RenameCheck want, string? targetName)
    {
        var p = t.File("Old.docx");
        t.File("Taken.docx");
        Assert.Equal(want, FileOps.CheckRename(p, name, out var target));
        if (targetName != null) Assert.Equal(t[targetName], target);
    }

    [Fact]
    public void A_change_of_case_only_is_a_rename()
    {
        var p = t.File("report.docx");
        Assert.Equal(FileOps.RenameCheck.Ok, FileOps.CheckRename(p, "Report", out var target));
        FileOps.Rename(p, target);
        Assert.Equal(["Report.docx"], Directory.GetFiles(t.Path).Select(Path.GetFileName));
    }

    [Fact]
    public void Copies_get_the_first_free_name()
    {
        var p = t.File("Plan.odt", content: "hello");
        Assert.Equal(t["Plan - Copy.odt"], FileOps.Copy(p, " - Copy"));
        Assert.Equal(t["Plan - Copy (2).odt"], FileOps.Copy(p, " - Copy"));
        t.File("Plan - copia.odt");
        Assert.Equal(t["Plan - copia (2).odt"], FileOps.CopyName(p, " - copia"));
        Assert.Equal("hello", File.ReadAllText(t["Plan - Copy (2).odt"]));
    }

    [Fact]
    public void Pdf_export_uses_a_private_profile_and_the_files_folder()
    {
        var p = t["My Files/Notes.docx"];
        Assert.Equal(t["My Files/Notes.pdf"], FileOps.PdfPath(p));
        var args = FileOps.PdfArgs(p, t["data/pdf-profile"]);
        Assert.Equal("--headless", args[0]);
        Assert.StartsWith("-env:UserInstallation=file:///", args[2]);
        Assert.Equal(["--convert-to", "pdf", "--outdir", t["My Files"], p], args[3..]);
    }

    [Fact]
    public void Update_log_status()
    {
        Lang.Set("en", "en");
        static string F(DateTime d) => d.ToString("yyyy/MM/dd HH:mm");
        Assert.Equal("Last check: not yet run.", UpdateLog.Status(null, F));
        Assert.Equal("Last check: 2026/12/01 09:30  ·  LibreOffice was updated successfully.",
            UpdateLog.Status("2026-12-01 09:30  LibreOffice was updated successfully.", F));
        Assert.Equal("Last check: not yet run.", UpdateLog.Status(t["missing.log"]));
    }

    [Theory]
    [InlineData(0, "No available upgrade found.", "You have the latest version of LibreOffice.")]
    [InlineData(0, "Successfully installed", "LibreOffice was updated successfully.")]
    [InlineData(1, "Something odd", "The update could not be completed right now. It will be tried again automatically.")]
    [InlineData(-1, "", "Could not check for updates right now. It will be tried again automatically.")]
    public void Winget_output_in_plain_words(int code, string output, string want) =>
        Assert.Equal(want, WindowsPlatform.UpdateMessage(code, output));

    [Fact]
    public void LibreOffice_versions_from_macos_plist_and_linux_output()
    {
        Assert.Equal("25.8.3.2", MacPlatform.PlistVersion("<dict><key>CFBundleShortVersionString</key>\n\t<string>25.8.3.2</string></dict>"));
        Assert.Null(MacPlatform.PlistVersion("<dict></dict>"));
        Assert.Equal("24.2.7.2", LinuxPlatform.VersionFromOutput("LibreOffice 24.2.7.2 420(Build:2)\n"));
        Assert.Equal("7.6.4.1", LinuxPlatform.VersionFromOutput("LibreOffice_Vanilla 7.6.4.1 e19e193f88cd6c0525a17fb7a176ed8e6a3e2aa1"));
        Assert.Null(LinuxPlatform.VersionFromOutput("command not found"));
    }

    [Fact]
    public void Each_os_layer_answers()
    {
        foreach (IPlatform p in new IPlatform[] { new WindowsPlatform(), new MacPlatform(), new LinuxPlatform() })
        {
            Assert.NotEmpty(p.Name);
            Assert.Equal(p.Name == "Windows", p.HasRecycleBin);
            Assert.Equal(p.Name == "Windows", p.HasUpdater);
            Assert.Equal(p.Name == "Windows", p.UpdateLog != null);
            Assert.Equal(p.Name != "Linux", p.CanShowProperties);
        }
    }

    [Fact]
    public void Mac_trash_reports_a_missing_file()
    {
        if (!OperatingSystem.IsMacOS()) Assert.Skip("macOS only");
        Assert.Throws<FileNotFoundException>(() => new MacPlatform().MoveToTrash(t["nope.docx"]));
    }

    /// <summary>Really moves a file to the Trash; opt-in, so test runs don't fill the Trash.</summary>
    [Fact]
    public void Mac_trash_moves_a_file_to_the_trash()
    {
        if (!OperatingSystem.IsMacOS() || Environment.GetEnvironmentVariable("LOHOME_TEST_TRASH") != "1") Assert.Skip("macOS, with LOHOME_TEST_TRASH=1");
        var p = t.File("lohome-trash-test.txt");
        new MacPlatform().MoveToTrash(p);
        Assert.False(File.Exists(p));
    }
}
