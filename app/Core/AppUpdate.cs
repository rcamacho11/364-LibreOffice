using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LOHome.Platform;

namespace LOHome.Core;

/// <summary>A published 364 LibreOffice release on GitHub.</summary>
/// <param name="Rollout">Percent of installs offered it by themselves (a "rollout: 25%" line in the release notes); 100 by default.</param>
public sealed record Release(Version Version, string Tag, string ZipUrl, string SigUrl, string? Sha256, string PageUrl, int Rollout = 100)
{
    /// <summary>One line for settings.txt: "tag|zip url|signature url|sha256|page url|rollout".</summary>
    public string Save() => string.Join('|', Tag, ZipUrl, SigUrl, Sha256 ?? "", PageUrl, Rollout);

    public static Release? Load(string line)
    {
        var p = line.Split('|');
        if (p.Length != 6 || AppUpdate.ParseTag(p[0]) is not { } v || !AppUpdate.IsOurDownload(p[1]) || !AppUpdate.IsOurDownload(p[2])
            || !int.TryParse(p[5], out var rollout)) return null;
        return new Release(v, p[0], p[1], p[2], p[3].Length == 0 ? null : p[3], p[4], rollout);
    }
}

/// <summary>
/// Updates of 364 LibreOffice itself (the app, extension, macros and templates), from the GitHub releases
/// that .github/workflows/app.yml makes for each v* tag. LibreOffice's own updates are separate (IPlatform.HasUpdater).
///
/// Once a day the app asks GitHub for the latest release. If it is newer, the window shows an update bar. Updating downloads
/// the release ZIP and its signature, checks the signature against <see cref="PublicKeys"/>, unpacks the ZIP in the data
/// folder and starts that release's scripts/update.sh (update.ps1 on Windows). The script waits for the app to quit, backs
/// up the installed app, runs setup unattended (which replaces everything in place), puts the backup back if setup fails,
/// records the result, and with "Update now" opens the app again. With automatic updates on (the default), the ZIP is
/// downloaded in the background and installed when the app quits, if LibreOffice is closed then.
///
/// Releases: "rollout: 25%" in the release notes offers it to a quarter of installs by themselves (Check now always finds it);
/// updateChannel=beta in settings.txt also takes pre-releases. To pull a bad release, delete it or mark it a pre-release.
/// </summary>
public static class AppUpdate
{
    public const string Repo = "rcamacho11/364-LibreOffice";
    public static readonly string LatestApi = $"https://api.github.com/repos/{Repo}/releases/latest";
    public static readonly string ListApi = $"https://api.github.com/repos/{Repo}/releases?per_page=20";
    static readonly string DownloadPrefix = $"https://github.com/{Repo}/releases/download/";

    /// <summary>
    /// The public halves (P-256, DER SubjectPublicKeyInfo, base64) of the keys CI signs releases with: the
    /// UPDATE_SIGNING_KEY secret. A release must be signed by one of them. To change keys, add the new one here,
    /// ship a release signed with the old key, then sign with the new one. Losing every private key means installed apps
    /// can't update themselves any more (users would download the ZIP once by hand).
    /// </summary>
    public static readonly string[] PublicKeys =
    [
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEpoXSOo7hkHNv5Ntb928FIXKzQIF3dEb6cssGneGsalLTsMts9z51LKnB4taRxM7YbSwdATaKi147r2W9lvV0/Q==",
    ];

    /// <summary>This app's version: the csproj's Version, which CI checks against the tag.</summary>
    public static Version Current { get; } = Normalize(typeof(AppUpdate).Assembly.GetName().Version ?? new Version(0, 0, 0));

    /// <summary>No network checks in tests, demo mode and snapshots. LOHOME_NO_UPDATE_CHECK=1 turns them off anywhere.</summary>
    public static bool Disabled =>
        Environment.GetEnvironmentVariable("LOHOME_NO_UPDATE_CHECK") == "1"
        || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LOHOME_DEMO_ROOT"))
        || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LOHOME_TEST_SNAPSHOT"));

    public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    /// <summary>"v2.1.0" or "2.1" as a version, else null.</summary>
    public static Version? ParseTag(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        var t = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(t, out var v) ? Normalize(v) : null;
    }

    /// <summary>Only release assets of this repository are downloaded.</summary>
    public static bool IsOurDownload(string url) => url.StartsWith(DownloadPrefix, StringComparison.Ordinal);

    /// <summary>GitHub's "latest release" JSON (one release; it leaves out drafts and pre-releases).</summary>
    public static Release? Parse(string json) => ParseJson(json, r => FromJson(r, prereleases: false));

    /// <summary>GitHub's release list: the newest release with our files, pre-releases included (the beta channel).</summary>
    public static Release? ParseList(string json) => ParseJson(json, list =>
        list.ValueKind != JsonValueKind.Array ? null
        : list.EnumerateArray().Select(r => FromJson(r, prereleases: true)).OfType<Release>().MaxBy(r => r.Version));

    static Release? ParseJson(string json, Func<JsonElement, Release?> read)
    {
        try { using var doc = JsonDocument.Parse(json); return read(doc.RootElement); }
        catch (JsonException) { return null; }
    }

    /// <summary>A release with our ZIP (364-LibreOffice-&lt;tag&gt;.zip) and its signature (.zip.sig), else null.</summary>
    static Release? FromJson(JsonElement r, bool prereleases)
    {
        if (r.ValueKind != JsonValueKind.Object || Bool(r, "draft") || (Bool(r, "prerelease") && !prereleases)) return null;
        var tag = Str(r, "tag_name");
        if (ParseTag(tag) is not { } version) return null;
        if (!r.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        string? zip = null, sig = null, sha = null;
        foreach (var a in assets.EnumerateArray())
        {
            var name = Str(a, "name");
            var url = Str(a, "browser_download_url");
            if (url == null || !IsOurDownload(url)) continue;
            if (name == $"364-LibreOffice-{tag}.zip")
            {
                zip = url;
                var digest = Str(a, "digest");   // "sha256:<hex>", on assets uploaded since mid-2025
                sha = digest != null && digest.StartsWith("sha256:", StringComparison.Ordinal) ? digest[7..].ToLowerInvariant() : null;
            }
            else if (name == $"364-LibreOffice-{tag}.zip.sig") sig = url;
        }
        if (zip == null || sig == null) return null;
        var m = System.Text.RegularExpressions.Regex.Match(Str(r, "body") ?? "", @"(?im)^\s*rollout:\s*(\d{1,3})\s*%");
        var rollout = m.Success ? Math.Clamp(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), 0, 100) : 100;
        return new Release(version, tag!, zip, sig, sha, Str(r, "html_url") ?? $"https://github.com/{Repo}/releases", rollout);
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    /// <summary>
    /// True if this install is in the release's rollout. Each install gets its own spot (0-99) for each release,
    /// so the same computers aren't always first.
    /// </summary>
    public static bool InRollout(Release r, string installId)
    {
        if (r.Rollout >= 100) return true;
        var h = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(installId + "/" + r.Tag));
        return BitConverter.ToUInt32(h, 0) % 100 < r.Rollout;
    }

    /// <summary>True if the signature (DER ECDSA over SHA-256, as openssl dgst -sha256 -sign makes it) is by one of our keys.</summary>
    public static bool SignatureValid(Stream data, byte[] signature, string[]? keys = null)
    {
        foreach (var k in keys ?? PublicKeys)
        {
            using var ec = ECDsa.Create();
            ec.ImportSubjectPublicKeyInfo(Convert.FromBase64String(k), out _);
            data.Position = 0;
            try
            {
                if (ec.VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)) return true;
            }
            catch (CryptographicException) { }
        }
        return false;
    }

    /// <summary>The project version inside an unpacked release (extension/description.xml), or null.</summary>
    public static Version? VersionIn(string root)
    {
        try
        {
            var xml = File.ReadAllText(Path.Combine(root, "extension", "description.xml"));
            var m = System.Text.RegularExpressions.Regex.Match(xml, @"<version\s+value=""([^""]+)""");
            return m.Success ? ParseTag(m.Groups[1].Value) : null;
        }
        catch (IOException) { return null; }
    }

    /// <summary>True once a day: the last check was 20 hours ago or more, or never, or is in the future (clock changed).</summary>
    public static bool CheckDue(string lastCheck, DateTime now) =>
        !DateTime.TryParseExact(lastCheck, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out var last)
        || now - last >= TimeSpan.FromHours(20) || last > now;

    public static HttpClient NewClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("364LibreOffice/" + Current);
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    /// <summary>The newest release (beta: pre-releases too), or null if there is none for us. Throws HttpRequestException when offline.</summary>
    public static async Task<Release?> FetchLatest(HttpClient http, bool beta = false, CancellationToken ct = default)
    {
        using var res = await http.GetAsync(beta ? ListApi : LatestApi, ct).ConfigureAwait(false);
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return null;   // no releases yet
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        return beta ? ParseList(json) : Parse(json);
    }

    /// <summary>
    /// Downloads a release and its signature, checks both, and unpacks it into &lt;updateDir&gt;/&lt;tag&gt;. Returns the unpacked
    /// project folder (the one holding scripts/). Throws InvalidDataException when the ZIP isn't signed by us, is damaged,
    /// holds another version than its tag says, or can't update itself.
    /// </summary>
    public static async Task<string> Download(HttpClient http, Release r, string updateDir, IPlatform os, string[]? keys = null, CancellationToken ct = default)
    {
        if (!IsOurDownload(r.ZipUrl) || !IsOurDownload(r.SigUrl)) throw new InvalidDataException("Not a 364 LibreOffice download: " + r.ZipUrl);
        Directory.CreateDirectory(updateDir);
        var zip = Path.Combine(updateDir, $"364-LibreOffice-{r.Tag}.zip");
        var dest = Path.Combine(updateDir, r.Tag);
        try
        {
            var sig = await http.GetByteArrayAsync(r.SigUrl, ct).ConfigureAwait(false);
            if (sig.Length > 1024) throw new InvalidDataException("The signature file is not a signature.");
            using (var res = await http.GetAsync(r.ZipUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                res.EnsureSuccessStatusCode();
                await using var f = File.Create(zip);
                await res.Content.CopyToAsync(f, ct).ConfigureAwait(false);
            }
            await using (var f = File.OpenRead(zip))
            {
                if (r.Sha256 != null && Convert.ToHexStringLower(await SHA256.HashDataAsync(f, ct).ConfigureAwait(false)) != r.Sha256)
                    throw new InvalidDataException("The download doesn't match its checksum.");
                if (!SignatureValid(f, sig, keys)) throw new InvalidDataException("The download isn't signed by 364 LibreOffice.");
            }
            if (Directory.Exists(dest)) Directory.Delete(dest, true);
            os.Unzip(zip, dest);
        }
        finally { try { File.Delete(zip); } catch (IOException) { } }

        var root = Directory.GetDirectories(dest).FirstOrDefault(d => File.Exists(Path.Combine(d, "scripts", os.UpdateScript)))
            ?? throw new InvalidDataException($"This release has no scripts/{os.UpdateScript}, so it can't update itself.");
        // A signed but older release published under a newer tag would otherwise install an old version.
        if (VersionIn(root) != r.Version) throw new InvalidDataException($"The download holds version {VersionIn(root)}, not {r.Version}.");
        return root;
    }

    /// <summary>
    /// What the update script left in &lt;updateDir&gt;/result.txt: "ok 2.1.0" or "failed 2.1.0", then removes the file.
    /// Returns (true/false, version), or null when there is no result.
    /// </summary>
    public static (bool Ok, string Version)? TakeResult(string updateDir)
    {
        var f = Path.Combine(updateDir, "result.txt");
        try
        {
            if (!File.Exists(f)) return null;
            var parts = File.ReadAllText(f).Trim().Split(' ', 2);
            File.Delete(f);
            return parts.Length == 2 && parts[0] is "ok" or "failed" ? (parts[0] == "ok", parts[1]) : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// Removes unpacked releases and backups left from earlier updates (keeps the result and the logs). Does nothing
    /// while an update script is running (it holds update/running, removed when done; older than 15 minutes is stale).
    /// </summary>
    public static void CleanUp(string updateDir)
    {
        try
        {
            if (!Directory.Exists(updateDir)) return;
            var running = Path.Combine(updateDir, "running");
            if (File.Exists(running) && DateTime.Now - File.GetLastWriteTime(running) < TimeSpan.FromMinutes(15)) return;
            File.Delete(running);
            foreach (var d in Directory.GetDirectories(updateDir)) Directory.Delete(d, true);
            foreach (var z in Directory.GetFiles(updateDir, "*.zip")) File.Delete(z);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

/// <summary>The update state behind the window's update bar and the settings page. Changed fires on any thread.</summary>
/// <param name="keys">The keys a release must be signed with; null: <see cref="AppUpdate.PublicKeys"/> (tests pass their own).</param>
public sealed class Updater(IPlatform os, SettingsFile settings, string updateDir, Func<HttpClient> http, string[]? keys = null)
{
    public event Action? Changed;

    /// <summary>A newer release than this app, once known.</summary>
    public Release? Available { get; private set; }
    /// <summary>The unpacked release, ready to install, once downloaded.</summary>
    public string? ReadyRoot { get; private set; }
    /// <summary>"latest", "available", "offline", "failed" (the last install of Available failed), or "" before any check.</summary>
    public string Status { get; private set; } = "";
    public string LastCheck => settings.Read("updateLastCheck", "");
    public bool Busy => checking != null || downloading != null;
    /// <summary>Set once the helper has been started; the window then quits.</summary>
    public bool Started { get; private set; }

    public bool Automatic
    {
        get => settings.Read("updateAuto", "on") != "off";
        set => settings.Write("updateAuto", value ? "on" : "off");
    }

    /// <summary>updateChannel=beta in settings.txt: pre-releases too.</summary>
    public bool Beta => settings.Read("updateChannel", "stable") == "beta";

    /// <summary>This install's random id, for staged rollouts only; it never leaves the computer.</summary>
    string InstallId
    {
        get
        {
            var id = settings.Read("updateId", "");
            if (id.Length == 0) settings.Write("updateId", id = Guid.NewGuid().ToString("N"));
            return id;
        }
    }

    /// <summary>Appends a line to update/updates.log (checks, downloads and why one was refused), for support.</summary>
    void Log(string what)
    {
        try
        {
            Directory.CreateDirectory(updateDir);
            var log = Path.Combine(updateDir, "updates.log");
            if (File.Exists(log) && new FileInfo(log).Length > 256 * 1024) File.Delete(log);
            File.AppendAllText(log, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {what}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    Task? checking;
    Task<string?>? downloading;

    /// <summary>
    /// At startup: reports the last update's result (null, or (ok, version)), shows a release found earlier, and checks
    /// GitHub if a day has passed. With Automatic on, the newer release is downloaded in the background.
    /// </summary>
    public (bool Ok, string Version)? Start(DateTime now)
    {
        var result = AppUpdate.TakeResult(updateDir);
        AppUpdate.CleanUp(updateDir);
        if (result is { Ok: true }) settings.Write("updateFailed", "");
        if (result is { Ok: false } r) settings.Write("updateFailed", r.Version);
        if (result is { } done) Log($"update to {done.Version}: {(done.Ok ? "installed" : "failed, see update.log")}");
        if (Release.Load(settings.Read("updateLatest", "")) is { } known) Offer(known);
        if (AppUpdate.CheckDue(LastCheck, now)) _ = Check();
        else if (Available != null && Automatic && !FailedBefore) _ = Prepare();
        return result;
    }

    /// <summary>True when installing Available failed before; it is then not retried by itself, only with Update now.</summary>
    public bool FailedBefore => Available != null && settings.Read("updateFailed", "") == Available.Version.ToString();

    /// <summary>
    /// Asks GitHub for the latest release: once a day, or (manual) from Check now, which also finds a release
    /// still being rolled out to others.
    /// </summary>
    public Task Check(bool manual = false) { lock (settings) return checking ??= Task.Run(() => Run(manual)); }

    async Task Run(bool manual)
    {
        try
        {
            var latest = await AppUpdate.FetchLatest(http(), Beta).ConfigureAwait(false);
            settings.Write("updateLastCheck", DateTime.Now.ToString("s", CultureInfo.InvariantCulture));
            settings.Write("updateLatest", latest?.Save() ?? "");
            if (manual && latest != null) settings.Write("updateOptIn", latest.Tag);
            Available = null;
            Status = "latest";
            Log($"checked{(Beta ? " (beta)" : "")}: latest {latest?.Tag ?? "none"}{(latest is { Rollout: < 100 } ? $" ({latest.Rollout}% rollout)" : "")}, this is {AppUpdate.Current}");
            if (latest != null) Offer(latest);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException)
        {
            Status = "offline";
            Log("check failed: " + e.Message);
        }
        finally { checking = null; Changed?.Invoke(); }
        if (Available != null && Automatic && !FailedBefore) await Prepare().ConfigureAwait(false);
    }

    void Offer(Release r)
    {
        if (r.Version <= AppUpdate.Current) return;
        if (!AppUpdate.InRollout(r, InstallId) && settings.Read("updateOptIn", "") != r.Tag) return;
        Available = r;
        Status = FailedBefore ? "failed" : "available";
        Changed?.Invoke();
    }

    /// <summary>Downloads and unpacks Available (once); returns the unpacked folder, or null if it failed.</summary>
    public Task<string?> Prepare()
    {
        if (ReadyRoot != null) return Task.FromResult<string?>(ReadyRoot);
        lock (settings) return downloading ??= Task.Run(Download);
    }

    async Task<string?> Download()
    {
        try
        {
            if (Available == null) return null;
            ReadyRoot = await AppUpdate.Download(http(), Available, updateDir, os, keys).ConfigureAwait(false);
            Log($"downloaded {Available.Tag}: signature good");
            return ReadyRoot;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Log($"download of {Available?.Tag} refused or failed: {e.Message}");
            return null;
        }
        finally { downloading = null; Changed?.Invoke(); }
    }

    /// <summary>
    /// Starts the downloaded release's update script, which waits for this app to quit, runs setup and (relaunch)
    /// opens the app again. False if nothing is downloaded, or LibreOffice is open (setup can't change its settings then).
    /// </summary>
    public bool Install(bool relaunch)
    {
        if (ReadyRoot == null || Started || os.LibreOfficeRunning()) return false;
        try
        {
            os.StartUpdate(ReadyRoot, Path.Combine(updateDir, "result.txt"), relaunch);
            Started = true;
            Log($"installing {Available?.Tag}{(relaunch ? " (Update now)" : " (on exit)")}");
            return true;
        }
        catch (Exception e) when (e is IOException or System.ComponentModel.Win32Exception or InvalidOperationException) { return false; }
    }

    /// <summary>When the window closes: installs a downloaded update by itself, if Automatic is on.</summary>
    public void InstallOnExit()
    {
        if (Automatic && !FailedBefore) Install(relaunch: false);
    }
}
