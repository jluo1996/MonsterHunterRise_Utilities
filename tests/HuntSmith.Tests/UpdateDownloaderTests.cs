using HuntSmith.Core.Updates;
using System.Net;
using System.Security.Cryptography;
using Xunit;

namespace HuntSmith.Tests;

public class UpdateDownloaderTests
{
    private sealed class BytesHandler(byte[] bytes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
        }
    }

    private sealed class SyncProgress(Action<double> onReport) : IProgress<double>
    {
        public void Report(double value)
        {
            onReport(value);
        }
    }

    private static ReleaseInfo Rel(string? sha)
    {
        return new("v3.0.12-nightly", "n", true, false, "u", "", DateTimeOffset.UnixEpoch, "https://x/a.msi", sha, 0);
    }

    private static (UpdateDownloader, string) Make(byte[] bytes)
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        return (new UpdateDownloader(new HttpClient(new BytesHandler(bytes)), dir), dir);
    }

    [Fact]
    public async Task VerifiesMatchingHashCaseInsensitively()
    {
        byte[] data = [1, 2, 3, 4];
        string sha = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        (UpdateDownloader d, _) = Make(data);
        double last = 0;
        string path = await d.DownloadAsync(Rel(sha), new SyncProgress(v => last = v), CancellationToken.None);
        Assert.Equal(data, File.ReadAllBytes(path));
        Assert.Equal(1.0, last);
    }

    [Fact]
    public async Task MismatchDeletesFileAndThrows()
    {
        (UpdateDownloader d, string dir) = Make([1, 2, 3]);
        _ = await Assert.ThrowsAsync<InvalidDataException>(
            () => d.DownloadAsync(Rel(new string('0', 64)), new SyncProgress(_ => { }), CancellationToken.None));
        Assert.Empty(Directory.GetFiles(dir));
    }

    [Fact]
    public async Task NoDigestSkipsVerification()
    {
        (UpdateDownloader d, _) = Make([9]);
        string path = await d.DownloadAsync(Rel(null), new SyncProgress(_ => { }), CancellationToken.None);
        Assert.True(File.Exists(path));
    }
}
