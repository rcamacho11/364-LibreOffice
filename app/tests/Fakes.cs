using LOHome.Core;
using LOHome.Platform;
using LOHome.Views;

namespace LOHome.Tests;

/// <summary>
/// This OS's platform, with the parts that reach outside the test (Trash, Finder, share sheet, settings apps,
/// winget) recorded instead of run. Name, Share and Properties can be set to act as another OS.
/// </summary>
sealed class FakePlatform(string name = "Windows") : IPlatform
{
    readonly IPlatform real = Os.Detect();
    public readonly List<string> Calls = [];

    public string Name { get; set; } = name;
    public string UiFont => real.UiFont;
    public string DataDir => real.DataDir;
    public bool DrawsTitleBar => false;
    public string CtrlLabel => real.CtrlLabel;
    public string AltLabel => real.AltLabel;
    public string ProfileDir => real.ProfileDir;
    public string? FindSoffice() => null;
    public FileSources FileSources(string? demoRoot) => new() { Roots = demoRoot == null ? [] : [demoRoot], Demo = true };
    public bool UsesCommandKey => real.UsesCommandKey;
    public void OpenWithDefaultApp(string path) => Calls.Add("default " + System.IO.Path.GetFileName(path));

    public bool HasRecycleBin => Name == "Windows";
    /// <summary>Set to make MoveToTrash fail with this message.</summary>
    public string? TrashError { get; set; }
    public void MoveToTrash(string path)
    {
        if (TrashError != null) throw new IOException(TrashError);
        Calls.Add("trash " + System.IO.Path.GetFileName(path));
        File.Delete(path);
    }
    public void ShowInFolder(string path) => Calls.Add("reveal " + System.IO.Path.GetFileName(path));
    public void OpenFolder(string dir) => Calls.Add("folder " + dir);
    public bool CanShare => Name == "Windows";
    public bool Share(string path) { Calls.Add("share " + System.IO.Path.GetFileName(path)); return ShareWorks; }
    public bool ShareWorks { get; set; } = true;
    public bool CanShowProperties => Name != "Linux";
    public bool ShowProperties(string path) { lock (Calls) Calls.Add("properties " + System.IO.Path.GetFileName(path)); return true; }
    public bool CanOpenLanguageSettings => Name != "Linux";
    public void OpenLanguageSettings() => Calls.Add("language settings");
    public string? LibreOfficeVersion(string? soffice) => "25.8.3.2";
    public bool HasUpdater => Name == "Windows";
    public string? UpdateLog { get; set; }
    public bool Running { get; set; }
    public string CheckForUpdatesNow() { lock (Calls) Calls.Add("check updates"); return "You have the latest version of LibreOffice."; }
    public bool LibreOfficeRunning() => Running;
    public string UpdateScript => "update.sh";
    public void Unzip(string zip, string dest) => System.IO.Compression.ZipFile.ExtractToDirectory(zip, dest, true);
    public void StartUpdate(string releaseRoot, string resultFile, bool relaunch)
    {
        lock (Calls) Calls.Add($"update {System.IO.Path.GetFileName(releaseRoot)}{(relaunch ? " relaunch" : "")}");
    }
}

/// <summary>Answers the window's dialogs from a script, and records what they said.</summary>
sealed class FakeDialogs : IDialogs
{
    public readonly List<string> Shown = [];
    public bool ConfirmAnswer = true;
    public string? PromptAnswer;

    public Task Alert(string message) { Shown.Add("alert: " + message); return Task.CompletedTask; }
    public Task<bool> Confirm(string title, string message, string okText, bool danger)
    {
        Shown.Add("confirm: " + title + " | " + message + " | " + okText + (danger ? " (danger)" : ""));
        return Task.FromResult(ConfirmAnswer);
    }
    public Task<string?> Prompt(string title, string label, string value, string okText)
    {
        Shown.Add("prompt: " + title + " | " + label + " | " + value);
        return Task.FromResult(PromptAnswer);
    }
}
