using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Tests;

public class UpdateStageTests
{
    [Theory]
    [InlineData("0.9.1-alpha", AppUpdate.Alpha)]
    [InlineData("v0.9.1-beta", AppUpdate.Beta)]
    [InlineData("0.9.1-beta+3f2a1c", AppUpdate.Beta)]
    [InlineData("1.0.0-rc", AppUpdate.Rc)]
    [InlineData("v1.0.0", AppUpdate.Final)]
    public void Stage_is_read_from_version_text(string text, int stage) =>
        Assert.Equal(stage, AppUpdate.ParseStage(text));

    [Fact]
    public void Same_number_with_later_stage_is_newer()
    {
        var v = new Version(0, 9, 1);
        Assert.True(AppUpdate.IsNewer(v, AppUpdate.Beta, v, AppUpdate.Alpha));
        Assert.True(AppUpdate.IsNewer(v, AppUpdate.Final, v, AppUpdate.Beta));
        Assert.False(AppUpdate.IsNewer(v, AppUpdate.Alpha, v, AppUpdate.Beta));
        Assert.False(AppUpdate.IsNewer(v, AppUpdate.Beta, v, AppUpdate.Beta));
        Assert.True(AppUpdate.IsNewer(new Version(0, 9, 2), AppUpdate.Alpha, v, AppUpdate.Final));

        var best = AppUpdate.NewerThan(v, AppUpdate.Alpha,
            new AppRelease(v, Stage: AppUpdate.Alpha), new AppRelease(v, Stage: AppUpdate.Beta));
        Assert.Equal("0.9.1-beta", best!.VersionText);
    }

    [Fact]
    public async Task A_newer_unsigned_release_does_not_hide_an_older_signed_one()
    {
        using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        string pub = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
        string sha = new('a', 64);
        object Rel(string tag, bool signed, bool pre = false)
        {
            string zip = $"Gimbo-Defragger-{tag}.zip";
            string sig = Convert.ToBase64String(key.SignData(System.Text.Encoding.UTF8.GetBytes($"{zip}\n{sha}"), System.Security.Cryptography.HashAlgorithmName.SHA256));
            return new
            {
                tag_name = tag, draft = false, prerelease = pre, body = signed ? $"x\n\n<!-- gimbo-signature\n{zip} {sig}\n-->\n" : "x",
                assets = new[] { new { name = zip, browser_download_url = $"https://github.com/x/y/releases/download/{tag}/{zip}", digest = "sha256:" + sha } },
            };
        }
        string json = System.Text.Json.JsonSerializer.Serialize(new[] { Rel("v9.9.9", signed: false), Rel("v3.2.0-beta", signed: true, pre: true), Rel("v3.1.0", signed: true) });
        using var http = new HttpClient(new Fixed(json));
        var final = await AppUpdate.CheckGitHubAsync(http, pub, default, includePrerelease: false, package: false);
        Assert.Equal("3.1.0", final!.VersionText);
        var pre = await AppUpdate.CheckGitHubAsync(http, pub, default, includePrerelease: true, package: false);
        Assert.Equal("3.2.0-beta", pre!.VersionText);
    }

    private sealed class Fixed(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(json) });
    }
}
