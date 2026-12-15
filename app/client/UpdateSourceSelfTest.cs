// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Collections.Generic;

namespace NekoDrop;

/// <summary>
/// --update-selftest: the URLs the updater would try for each choice of the
/// download source. Pure URL bookkeeping, no network: 自动 starts at github.com
/// and then walks the mirrors, 官方源 keeps to github.com, and a mirror keeps to
/// itself. A mirror only carries bytes; the SHA-256 still comes from GitHub.
/// </summary>
static class UpdateSourceSelfTest
{
    const string Url = "https://github.com/waves1106/AuroraDrop/releases/download/v9.9.9/AuroraDrop-v9.9.9-Setup-x64.exe";
    static readonly string M1 = Updater.Mirrors[0] + Url;
    static readonly string M2 = Updater.Mirrors[1] + Url;

    public static int Run()
    {
        var failed = 0;
        void Check(string name, bool ok)
        {
            Console.WriteLine($"{name}: {(ok ? "ok" : "FAIL")}");
            if (!ok) failed++;
        }

        var github = Updater.DownloadSources(Url, "github");
        Check("github only", github.Count == 1 && github[0] == Url);

        var auto = Updater.DownloadSources(Url, "auto");
        Check("auto: github, then both mirrors", auto.Count == 3 && auto[0] == Url && auto[1] == M1 && auto[2] == M2);

        var old = Updater.DownloadSources(Url, "");
        Check("a settings file from before the picker counts as auto", old.Count == 3 && old[1] == M1);

        var first = Updater.DownloadSources(Url, Updater.Mirrors[0]);
        Check("mirror 1 alone", first.Count == 1 && first[0] == M1);

        var second = Updater.DownloadSources(Url, Updater.Mirrors[1]);
        Check("mirror 2 alone", second.Count == 1 && second[0] == M2);

        var custom = Updater.DownloadSources(Url, "https://mirror.example.com/gh");
        Check("a hand-written mirror prefix joins plainly", custom.Count == 1 && custom[0] == "https://mirror.example.com/gh/" + Url);

        foreach (var bad in new[] { "gh-proxy.com", "http://gh-proxy.com/", "https://gh-proxy.com/?x=1", "https://gh-proxy.com/#a" })
            Check($"'{bad}' falls back to auto", Updater.DownloadSources(Url, bad).Count == 3);

        var future = new Version(9, 9, 9);
        Check("source release blocks update execution", Updater.DerivativeBuild);
        Check("canonical setup name", Updater.InstallerName(new Version(1, 1, 0)) == "AuroraDrop-v1.1.0-Setup-x64.exe");
        const string sha = "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789";
        const string api = """
            [{"tag_name":"v9.9.9","prerelease":false,"draft":false,"assets":[{
              "name":"AuroraDrop-v9.9.9-Setup-x64.exe",
              "browser_download_url":"https://github.com/waves1106/AuroraDrop/releases/download/v9.9.9/AuroraDrop-v9.9.9-Setup-x64.exe",
              "digest":"sha256:abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789"}]}]
            """;
        var sourceOnly = api.Replace("AuroraDrop-v9.9.9-Setup-x64.exe", "AuroraDrop-v9.9.9-Source.zip");
        Check("source-only releases cannot offer installations", Updater.ParseReleases(sourceOnly, false) is null &&
            Updater.ParseReleases(sourceOnly, true) is null);
        var release = Updater.ParseReleases(api, false);
        Check("AuroraDrop API asset, URL and digest", release?.Version == future && release.Url == Url && release.Sha256 == sha);
        Check("wrong repository rejected", Updater.ParseReleases(api.Replace("waves1106", "other"), true) is null);
        Check("wrong architecture rejected", Updater.ParseReleases(api.Replace("x64", "arm64"), true) is null);
        Check("legacy asset rejected", Updater.ParseReleases(api.Replace("AuroraDrop-v9.9.9-Setup-x64.exe", "nekodrop-9.9.9-setup.exe"), true) is null);
        Check("mismatching tag rejected", Updater.ParseReleases(api.Replace("download/v9.9.9", "download/v8.0.0"), true) is null);
        Check("malformed hash rejected", Updater.ParseReleases(api.Replace(sha, "invalid"), true) is null);
        Check("same version rejected", Updater.ParseReleases(api.Replace("9.9.9", Updater.Current.ToString()), true) is null);
        Check("draft rejected", Updater.ParseReleases(api.Replace("\"draft\":false", "\"draft\":true"), true) is null);
        var preview = api.Replace("\"prerelease\":false", "\"prerelease\":true");
        Check("preview requires opt-in", Updater.ParseReleases(preview, false) is null && Updater.ParseReleases(preview, true)?.Preview == true);

        // The rate-limited path (#274): the digest lives in the expanded-asset
        // fragment, next to the setup row rather than the release page.
        const string fragment = """
            <ul><li class="Box-row"><a href="/waves1106/AuroraDrop/releases/download/v9.9.9/AuroraDrop-v9.9.9-Setup-x64.exe.asc">sig</a>
            <span>sha256:1111111111111111111111111111111111111111111111111111111111111111</span></li>
            <li class="Box-row"><a href="/waves1106/AuroraDrop/releases/download/v9.9.9/AuroraDrop-v9.9.9-Setup-x64.exe">setup</a>
            <span>sha256:ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789</span></li></ul>
            """;
        Check("digest comes from the setup row", Updater.DigestFromExpandedAssets(fragment, future) == sha);
        Check("no setup asset, no digest", Updater.DigestFromExpandedAssets(fragment, new Version(1, 0, 0)) is null);
        Check("junk fragment, no digest", Updater.DigestFromExpandedAssets("<html>nope</html>", future) is null);
        Check("adjacent row cannot supply the setup digest", Updater.DigestFromExpandedAssets(fragment.Replace("setup</a>", "setup</a></li><li>"), future) is null);
        Check("other repository cannot supply digest", Updater.DigestFromExpandedAssets(fragment.Replace("waves1106", "other"), future) is null);

        // The preview fallback reads releases.atom; a release note with a raw 0x0C
        // (form feed) makes it invalid XML, so the feed is cleaned before parsing.
        Check("control characters are stripped", Updater.StripInvalidXmlChars("a\u000Cb\u0000c\td\ne") == "abc\td\ne");
        const string dirtyAtom = "<feed xmlns=\"http://www.w3.org/2005/Atom\"><entry><link href=\"https://github.com/waves1106/AuroraDrop/releases/tag/v9.9.9\"/></entry><content>bad \u000C char</content></feed>";
        var (_, atomTag, _) = Updater.BestTagFromAtom(dirtyAtom);
        Check("dirty atom still yields its tag", atomTag == "v9.9.9");
        const string tagPage = "<a href=\"/waves1106/AuroraDrop/releases/tag/v9.9.9\">x</a><a href=\"/waves1106/AuroraDrop/releases/tag/v1.0.0\">";
        var (_, pageTag, _) = Updater.BestTagFromPage(tagPage);
        Check("releases page yields the newest tag", pageTag == "v9.9.9");

        Console.WriteLine(failed == 0 ? "update-selftest: OK" : $"update-selftest: {failed} failed");
        return failed;
    }
}
