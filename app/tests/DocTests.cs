using LOHome.Core;

namespace LOHome.Tests;

public class DocTests
{
    [Fact]
    public void Doc_parts()
    {
        var d = new Doc { Path = Path.Combine("home", "me", "Report.DOCX") };
        Assert.Equal("Report.DOCX", d.Name);
        Assert.Equal(Path.Combine("home", "me"), d.Folder);
        Assert.Equal(".docx", d.Ext);
        Assert.Same(DocKind.Writer, d.Kind);
    }

    [Theory]
    [InlineData(".xlsm", "calc")]
    [InlineData(".csv", "calc")]
    [InlineData(".ppt", "impress")]
    [InlineData(".odg", "draw")]
    [InlineData(".txt", "writer")]
    [InlineData(".pdf", null)]
    [InlineData(".zip", null)]
    public void Kind_by_extension(string ext, string? key) => Assert.Equal(key, DocKind.Of(ext)?.Key);

    [Fact]
    public void DocExts_is_the_wpf_list()
    {
        string[] wpf = [".docx", ".doc", ".odt", ".rtf", ".txt", ".xlsx", ".xls", ".xlsm", ".ods", ".csv", ".pptx", ".ppt", ".odp", ".odg", ".pdf"];
        Assert.True(DocKind.DocExts.SetEquals(wpf));
    }

    [Theory]
    [InlineData("/Users/me/Documents/Work", "/Users/me", "Documents » Work")]
    [InlineData("/Users/me", "/Users/me/", "~")]
    [InlineData("/Users/meg/Documents", "/Users/me", "/Users/meg/Documents")]   // a different user whose name starts the same
    [InlineData("/Volumes/USB", "/Users/me", "/Volumes/USB")]
    [InlineData(@"C:\Users\me\Desktop\a", @"C:\Users\me", "Desktop » a")]
    public void ShortFolder(string folder, string home, string expected) => Assert.Equal(expected, Paths.ShortFolder(folder, home));
}
