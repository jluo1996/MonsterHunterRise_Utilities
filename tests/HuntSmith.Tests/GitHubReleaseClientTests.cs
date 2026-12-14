using System.Net;
using HuntSmith.Core.Updates;
using Xunit;

namespace HuntSmith.Tests;

public class GitHubReleaseClientTests
{
    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private const string Json = """
    [
      {"tag_name":"v3.0.12-nightly","name":"Nightly","prerelease":true,"draft":false,"html_url":"https://x/n","body":"notes",
       "published_at":"2026-01-02T03:04:05Z",
       "assets":[{"name":"HuntSmith.msi","browser_download_url":"https://x/n.msi","size":42,"digest":"sha256:ABCD"}]},
      {"tag_name":"v3.0.11","name":"Stable","prerelease":false,"draft":false,"html_url":"https://x/s","body":"",
       "published_at":"2026-01-01T00:00:00Z",
       "assets":[{"name":"HuntSmith.msi","browser_download_url":"https://x/s.msi","size":1}]}
    ]
    """;

    [Fact]
    public async Task StableChannelPicksStableAndLeavesDigestNull()
    {
        GitHubReleaseClient client = new(new HttpClient(new FakeHandler(HttpStatusCode.OK, Json)));
        ReleaseInfo? r = await client.CheckAsync("3.0.10.1", false, CancellationToken.None);
        Assert.Equal("v3.0.11", r?.Tag);
        Assert.Equal("https://x/s.msi", r?.MsiUrl);
        Assert.Null(r?.MsiSha256);
    }

    [Fact]
    public async Task PrereleaseChannelParsesMsiAssetAndDigest()
    {
        GitHubReleaseClient client = new(new HttpClient(new FakeHandler(HttpStatusCode.OK, Json)));
        ReleaseInfo? r = await client.CheckAsync("3.0.10.1", true, CancellationToken.None);
        Assert.Equal("v3.0.12-nightly", r?.Tag);
        Assert.Equal("ABCD", r?.MsiSha256);
        Assert.Equal(42, r?.MsiSize);
        Assert.Equal("https://x/n", r?.HtmlUrl);
    }

    [Fact]
    public async Task RateLimitThrows()
    {
        GitHubReleaseClient client = new(new HttpClient(new FakeHandler(HttpStatusCode.Forbidden, "{}")));
        _ = await Assert.ThrowsAsync<HttpRequestException>(() => client.CheckAsync("3.0.1", true, CancellationToken.None));
    }

    [Fact]
    public async Task SendsUserAgent()
    {
        FakeHandler handler = new(HttpStatusCode.OK, "[]");
        _ = await new GitHubReleaseClient(new HttpClient(handler)).CheckAsync("3.0.1", true, CancellationToken.None);
        Assert.NotEmpty(handler.Request!.Headers.UserAgent);
    }
}
