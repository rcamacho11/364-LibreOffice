namespace LOHome.Tests;

/// <summary>A fresh folder under the temp folder, deleted afterwards.</summary>
sealed class TempDir : IDisposable
{
    public string Path { get; } = Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "lohome-test-" + Guid.NewGuid().ToString("N"))).FullName;

    public string this[string relative] => System.IO.Path.Combine(Path, relative);

    /// <summary>Creates a file (and its folders) with the given last-write time.</summary>
    public string File(string relative, DateTime? modified = null, string content = "x")
    {
        var p = this[relative];
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)!);
        System.IO.File.WriteAllText(p, content);
        if (modified is { } m) System.IO.File.SetLastWriteTime(p, m);
        return p;
    }

    public void Dispose()
    {
        try { Directory.Delete(Path, true); } catch (IOException) { }
    }
}
