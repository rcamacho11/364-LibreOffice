using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using LOHome.Core;

namespace LOHome.Tests;

public class AppUpdateTests
{
    const string Dl = "https://github.com/rcamacho11/364-LibreOffice/releases/download/";

    static string Release(string tag, string? digest = null, string? asset = null, bool prerelease = false, bool sig = true, string body = "") => $$"""
        {"tag_name": "{{tag}}", "html_url": "https://github.com/rcamacho11/364-LibreOffice/releases/tag/{{tag}}",
         "draft": false, "prerelease": {{(prerelease ? "true" : "false")}}, "body": {{System.Text.Json.JsonSerializer.Serialize(body)}},
         "assets": [{"name": "notes.txt", "browser_download_url": "{{Dl}}{{tag}}/notes.txt"},
                    {"name": "{{asset ?? $"364-LibreOffice-{tag}.zip"}}", "browser_download_url": "{{Dl}}{{tag}}/{{asset ?? $"364-LibreOffice-{tag}.zip"}}"
                     {{(digest == null ? "" : $", \"digest\": \"{digest}\"")}}}
                    {{(sig ? $", {{\"name\": \"364-LibreOffice-{tag}.zip.sig\", \"browser_download_url\": \"{Dl}{tag}/364-LibreOffice-{tag}.zip.sig\"}}" : "")}}]}
        """;

    [Theory]
    [InlineData("v2.1.0", "2.1.0")]
    [InlineData("2.1", "2.1.0")]
    [InlineData("V10.0.3", "10.0.3")]
    public void ParseTag_reads_release_tags(string tag, string want) => Assert.Equal(Version.Parse(want), AppUpdate.ParseTag(tag));

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData(null)]
    public void ParseTag_rejects_other_tags(string? tag) => Assert.Null(AppUpdate.ParseTag(tag));

    [Fact]
    public void Parse_finds_the_zip_its_signature_and_checksum()
    {
        var r = AppUpdate.Parse(Release("v2.1.0", "sha256:ABCDEF"));
        Assert.NotNull(r);
        Assert.Equal(new Version(2, 1, 0), r.Version);
        Assert.Equal(Dl + "v2.1.0/364-LibreOffice-v2.1.0.zip", r.ZipUrl);
        Assert.Equal(Dl + "v2.1.0/364-LibreOffice-v2.1.0.zip.sig", r.SigUrl);
        Assert.Equal("abcdef", r.Sha256);
        Assert.Equal(100, r.Rollout);
        Assert.EndsWith("/releases/tag/v2.1.0", r.PageUrl);
    }

    [Fact]
    public void Parse_ignores_unsigned_releases_other_zips_prereleases_and_bad_json()
    {
        Assert.Null(AppUpdate.Parse(Release("v2.1.0", sig: false)));
        Assert.Null(AppUpdate.Parse(Release("v2.1.0", asset: "something-else.zip")));
        Assert.Null(AppUpdate.Parse(Release("v2.1.0", prerelease: true)));
        Assert.Null(AppUpdate.Parse("{not json"));
        Assert.Null(AppUpdate.Parse("""{"tag_name": "v2.1.0"}"""));
    }

    [Theory]
    [InlineData("rollout: 25%", 25)]
    [InlineData("## Changes\n- faster\n\nRollout: 5 %\n", 5)]
    [InlineData("rollout: 250%", 100)]
    [InlineData("no rollout line", 100)]
    public void Rollout_comes_from_the_release_notes(string body, int want) =>
        Assert.Equal(want, AppUpdate.Parse(Release("v2.1.0", body: body))!.Rollout);

    [Fact]
    public void Rollout_takes_about_the_given_share_of_installs_and_is_stable()
    {
        var r = AppUpdate.Parse(Release("v2.1.0", body: "rollout: 20%"))!;
        var ids = Enumerable.Range(0, 2000).Select(i => "install" + i).ToList();
        var share = ids.Count(id => AppUpdate.InRollout(r, id)) / 2000.0;
        Assert.InRange(share, 0.16, 0.24);
        Assert.Equal(AppUpdate.InRollout(r, "abc"), AppUpdate.InRollout(r, "abc"));
        Assert.All(ids, id => Assert.True(AppUpdate.InRollout(r with { Rollout = 100 }, id)));
        Assert.All(ids, id => Assert.False(AppUpdate.InRollout(r with { Rollout = 0 }, id)));
    }

    [Fact]
    public void Beta_list_takes_the_newest_release_with_our_files()
    {
        var list = $"[{Release("v2.1.0")}, {Release("v2.2.0", prerelease: true)}, {Release("v2.3.0", sig: false)}]";
        Assert.Equal("v2.2.0", AppUpdate.ParseList(list)?.Tag);
        Assert.Null(AppUpdate.ParseList("{}"));
    }

    [Fact]
    public void Only_this_repositorys_downloads_are_trusted()
    {
        Assert.True(AppUpdate.IsOurDownload(Dl + "v2.1.0/364-LibreOffice-v2.1.0.zip"));
        Assert.False(AppUpdate.IsOurDownload("https://github.com/someone-else/364-LibreOffice/releases/download/v2.1.0/x.zip"));
        Assert.False(AppUpdate.IsOurDownload("http://github.com/rcamacho11/364-LibreOffice/releases/download/v2.1.0/x.zip"));
        Assert.Null(AppUpdate.Parse(Release("v2.1.0").Replace(Dl, "https://example.com/")));
    }

    [Fact]
    public void Release_round_trips_through_settings()
    {
        var r = AppUpdate.Parse(Release("v2.1.0", "sha256:ab", body: "rollout: 30%"))!;
        Assert.Equal(r, LOHome.Core.Release.Load(r.Save()));
        Assert.Null(LOHome.Core.Release.Load(""));
        Assert.Null(LOHome.Core.Release.Load("v2.1.0|https://example.com/x.zip|https://example.com/x.sig||page|100"));
    }

    [Fact]
    public void Checks_once_a_day()
    {
        var now = new DateTime(2026, 12, 14, 9, 0, 0);
        Assert.True(AppUpdate.CheckDue("", now));
        Assert.True(AppUpdate.CheckDue("garbage", now));
        Assert.False(AppUpdate.CheckDue("2026-12-14T08:00:00", now));
        Assert.True(AppUpdate.CheckDue("2026-12-13T09:00:00", now));
        Assert.True(AppUpdate.CheckDue("2026-12-20T09:00:00", now));   // clock went back
    }

    [Fact]
    public void Signatures_are_checked_against_the_given_keys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var data = new MemoryStream("release bytes"u8.ToArray());
        var sig = key.SignData(data.ToArray(), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        var pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        var otherPub = Convert.ToBase64String(other.ExportSubjectPublicKeyInfo());
        Assert.True(AppUpdate.SignatureValid(data, sig, [pub]));
        Assert.True(AppUpdate.SignatureValid(data, sig, [otherPub, pub]));   // a second key, while changing keys
        Assert.False(AppUpdate.SignatureValid(data, sig, [otherPub]));
        Assert.False(AppUpdate.SignatureValid(new MemoryStream("other bytes"u8.ToArray()), sig, [pub]));
        Assert.False(AppUpdate.SignatureValid(data, [1, 2, 3], [pub]));
    }

    /// <summary>CI signs with "openssl dgst -sha256 -sign key.pem"; this signature was made that way (with a throwaway key).</summary>
    [Fact]
    public void An_openssl_signature_verifies()
    {
        const string pub = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEIYAdYmQlh0cVo7BtdrX+lYBkof4U3BkjHjbNz6bqhqee5lcNUgpaXjl2JHntjxhmkFF6A9ok8sQAL92You2R3g==";
        var sig = Convert.FromBase64String("MEYCIQDtOFijGt4+hoADoPvETFpXHeMijjWOv3jq3hgm+OnRmAIhAK03fQfMv3Ab7/WLk7sOKgu6LitDfe0GuBEjzF1MaOgC");
        Assert.True(AppUpdate.SignatureValid(new MemoryStream("release bytes from openssl"u8.ToArray()), sig, [pub]));
        Assert.False(AppUpdate.SignatureValid(new MemoryStream("release bytes from openssl"u8.ToArray()), sig));   // not one of our keys
    }

    [Fact]
    public void The_built_in_key_is_a_P256_public_key()
    {
        using var ec = ECDsa.Create();
        foreach (var k in AppUpdate.PublicKeys)
        {
            ec.ImportSubjectPublicKeyInfo(Convert.FromBase64String(k), out _);
            Assert.Equal(256, ec.KeySize);
        }
        Assert.NotEmpty(AppUpdate.PublicKeys);
    }

    [Fact]
    public void TakeResult_reads_and_removes_the_scripts_result()
    {
        using var t = new TempDir();
        Assert.Null(AppUpdate.TakeResult(t.Path));
        t.File("result.txt", content: "ok 2.1.0\n");
        Assert.Equal((true, "2.1.0"), AppUpdate.TakeResult(t.Path));
        Assert.False(File.Exists(t["result.txt"]));
        t.File("result.txt", content: "failed 2.1.0");
        Assert.Equal((false, "2.1.0"), AppUpdate.TakeResult(t.Path));
    }

    [Fact]
    public void CleanUp_leaves_a_running_update_alone()
    {
        using var t = new TempDir();
        t.File("v9.0.0/x/scripts/update.sh");
        t.File("running");
        AppUpdate.CleanUp(t.Path);
        Assert.True(Directory.Exists(t["v9.0.0"]));
        File.SetLastWriteTime(t["running"], DateTime.Now.AddHours(-1));   // stale: the script died
        AppUpdate.CleanUp(t.Path);
        Assert.False(Directory.Exists(t["v9.0.0"]));
        Assert.False(File.Exists(t["running"]));
    }
}

/// <summary>The whole flow against a fake GitHub: check, download, verify, unpack, start the release's script.</summary>
public sealed class UpdaterTests : IDisposable
{
    readonly TempDir t = new();
    readonly FakePlatform os = new();
    readonly FakeGitHub gh = new();
    readonly SettingsFile settings;

    public UpdaterTests() => settings = new SettingsFile(t["data/settings.txt"]);
    public void Dispose() { t.Dispose(); gh.Dispose(); }

    Updater Make() => new(os, settings, t["data/update"], () => new HttpClient(gh, false), [gh.PublicKey]);

    static readonly string Next = $"v{AppUpdate.Current.Major + 1}.0.0";
    static readonly string NextVersion = Next.TrimStart('v');

    [Fact]
    public async Task Finds_downloads_verifies_and_installs_a_newer_release()
    {
        gh.Publish(Next);
        var u = Make();
        u.Automatic = false;
        await u.Check();
        Assert.Equal(NextVersion, u.Available?.Version.ToString());
        Assert.Equal("available", u.Status);
        Assert.Null(u.ReadyRoot);   // not automatic: nothing downloaded yet

        var root = await u.Prepare();
        Assert.NotNull(root);
        Assert.True(File.Exists(Path.Combine(root, "scripts", "update.sh")));

        Assert.True(u.Install(relaunch: true));
        Assert.Contains($"update 364-LibreOffice-{Next} relaunch", os.Calls);
        Assert.False(u.Install(relaunch: true));   // only once
        Assert.Contains("signature good", File.ReadAllText(t["data/update/updates.log"]));
    }

    [Fact]
    public async Task Same_or_older_release_is_not_offered()
    {
        gh.Publish("v" + AppUpdate.Current);
        var u = Make();
        await u.Check();
        Assert.Null(u.Available);
        Assert.Equal("latest", u.Status);
        Assert.NotEqual("", u.LastCheck);
    }

    [Fact]
    public async Task Automatic_downloads_at_once_and_installs_on_exit()
    {
        gh.Publish(Next);
        var u = Make();
        await u.Check();
        for (int i = 0; i < 200 && u.ReadyRoot == null; i++) await Task.Delay(25);
        Assert.NotNull(u.ReadyRoot);
        u.InstallOnExit();
        Assert.Contains($"update 364-LibreOffice-{Next}", os.Calls);
    }

    [Fact]
    public async Task Not_installed_while_LibreOffice_is_open_or_when_automatic_is_off()
    {
        gh.Publish(Next);
        var u = Make();
        u.Automatic = false;
        await u.Check();
        await u.Prepare();
        u.InstallOnExit();
        Assert.DoesNotContain(os.Calls, c => c.StartsWith("update"));
        os.Running = true;
        Assert.False(u.Install(relaunch: true));
        Assert.DoesNotContain(os.Calls, c => c.StartsWith("update"));
    }

    [Theory]
    [InlineData("checksum")]
    [InlineData("unsigned")]
    [InlineData("other key")]
    [InlineData("old version inside")]
    public async Task A_bad_download_is_refused(string how)
    {
        gh.Publish(Next, digest: how == "checksum" ? "sha256:" + new string('0', 64) : null,
            signWith: how == "other key" ? ECDsa.Create(ECCurve.NamedCurves.nistP256) : null,
            unsigned: how == "unsigned", inside: how == "old version inside" ? "1.0.0" : null);
        var u = Make();
        u.Automatic = false;
        await u.Check();
        Assert.Null(await u.Prepare());
        Assert.False(u.Install(relaunch: false));
        Assert.Contains("refused or failed", File.ReadAllText(t["data/update/updates.log"]));
    }

    [Fact]
    public async Task Offline_is_reported_and_a_known_release_is_still_offered()
    {
        gh.Publish(Next);
        var u = Make();
        u.Automatic = false;
        await u.Check();
        gh.Offline = true;
        settings.Write("updateLastCheck", "");
        var again = Make();
        again.Start(DateTime.Now);
        Assert.NotNull(again.Available);   // from settings.txt, before the network answers
        await again.Check();
        Assert.Equal("offline", again.Status);
    }

    [Fact]
    public async Task A_staged_release_is_offered_by_itself_only_inside_the_rollout_but_Check_now_finds_it()
    {
        gh.Publish(Next, body: "rollout: 0%");
        var u = Make();
        u.Automatic = false;
        await u.Check();
        Assert.Null(u.Available);
        await u.Check(manual: true);
        Assert.NotNull(u.Available);
        await Make().Check();   // a later daily check keeps offering what the user asked for
        var later = Make();
        later.Start(DateTime.Now);
        Assert.NotNull(later.Available);
    }

    [Fact]
    public async Task Beta_installs_also_get_prereleases()
    {
        gh.Publish(Next, prerelease: true);
        var u = Make();
        u.Automatic = false;
        await u.Check();
        Assert.Null(u.Available);
        settings.Write("updateChannel", "beta");
        await u.Check();
        Assert.Equal(NextVersion, u.Available?.Version.ToString());
    }

    [Fact]
    public void A_failed_install_is_reported_once_and_not_retried_by_itself()
    {
        gh.Publish(Next);
        settings.Write("updateLatest", AppUpdate.Parse(gh.LatestJson!)!.Save());
        settings.Write("updateLastCheck", DateTime.Now.ToString("s", System.Globalization.CultureInfo.InvariantCulture));
        t.File("data/update/result.txt", content: "failed " + NextVersion);
        var u = Make();
        Assert.Equal((false, NextVersion), u.Start(DateTime.Now));
        Assert.True(u.FailedBefore);
        Assert.Equal("failed", u.Status);
        u.InstallOnExit();
        Assert.DoesNotContain(os.Calls, c => c.StartsWith("update"));
        Assert.Null(Make().Start(DateTime.Now));   // the result is reported only once
    }

    /// <summary>Answers the GitHub API and serves signed release ZIPs.</summary>
    sealed class FakeGitHub : HttpMessageHandler
    {
        readonly ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        public string PublicKey => Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        public string? LatestJson;
        string? listJson;
        public bool Offline;
        readonly Dictionary<string, byte[]> files = [];

        public void Publish(string tag, string? digest = null, ECDsa? signWith = null, bool unsigned = false,
            string? inside = null, string body = "", bool prerelease = false)
        {
            var name = $"364-LibreOffice-{tag}";
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                void Add(string path, string text) { using var w = new StreamWriter(zip.CreateEntry($"{name}/{path}").Open()); w.Write(text); }
                Add("scripts/update.sh", "#!/bin/bash\n");
                Add("scripts/update.ps1", "# update\n");
                Add("extension/description.xml", $"<description><version value=\"{inside ?? tag.TrimStart('v')}\"/></description>");
            }
            var url = $"https://github.com/rcamacho11/364-LibreOffice/releases/download/{tag}/{name}.zip";
            files[url] = ms.ToArray();
            var sig = (signWith ?? key).SignData(files[url], HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
            files[url + ".sig"] = unsigned ? "not a signature"u8.ToArray() : sig;
            digest ??= "sha256:" + Convert.ToHexStringLower(SHA256.HashData(files[url]));
            var json = $$"""
                {"tag_name": "{{tag}}", "html_url": "https://github.com/rcamacho11/364-LibreOffice/releases/tag/{{tag}}",
                 "prerelease": {{(prerelease ? "true" : "false")}}, "body": "{{body}}",
                 "assets": [{"name": "{{name}}.zip", "browser_download_url": "{{url}}", "digest": "{{digest}}"},
                            {"name": "{{name}}.zip.sig", "browser_download_url": "{{url}}.sig"}]}
                """;
            listJson = "[" + json + "]";
            LatestJson = prerelease ? null : json;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            if (Offline) throw new HttpRequestException("offline");
            var url = req.RequestUri!.ToString();
            string? json = url == AppUpdate.LatestApi ? LatestJson : url == AppUpdate.ListApi ? listJson : null;
            if (url == AppUpdate.LatestApi || url == AppUpdate.ListApi)
                return Task.FromResult(json == null ? new HttpResponseMessage(HttpStatusCode.NotFound) : new HttpResponseMessage { Content = new StringContent(json) });
            return Task.FromResult(files.TryGetValue(url, out var bytes)
                ? new HttpResponseMessage { Content = new ByteArrayContent(bytes) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        protected override void Dispose(bool disposing) { if (disposing) key.Dispose(); base.Dispose(disposing); }
    }
}
