using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace HuntSmith.Core.Updates;

public interface IUpdateChecker
{
    Task<ReleaseInfo?> CheckAsync(string installedVersion, bool includePrerelease, CancellationToken ct);
}

public sealed class GitHubReleaseClient(HttpClient http, bool preview = false) : IUpdateChecker
{
    public const string ReleasesUrl =
        "https://api.github.com/repos/jluo1996/HuntSmith/releases?per_page=30";

    private sealed record Asset(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("browser_download_url")] string? Url,
        [property: JsonPropertyName("size")] long Size,
        [property: JsonPropertyName("digest")] string? Digest);

    private sealed record Release(
        [property: JsonPropertyName("tag_name")] string? Tag,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("prerelease")] bool Prerelease,
        [property: JsonPropertyName("draft")] bool Draft,
        [property: JsonPropertyName("html_url")] string? HtmlUrl,
        [property: JsonPropertyName("body")] string? Body,
        [property: JsonPropertyName("published_at")] DateTimeOffset? PublishedAt,
        [property: JsonPropertyName("assets")] List<Asset>? Assets);

    public async Task<ReleaseInfo?> CheckAsync(string installedVersion, bool includePrerelease, CancellationToken ct)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, ReleasesUrl);
        request.Headers.UserAgent.ParseAdd("HuntSmith-Updater");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using HttpResponseMessage response = await http.SendAsync(request, ct);
        _ = response.EnsureSuccessStatusCode();
        List<Release> releases = await response.Content.ReadFromJsonAsync<List<Release>>(ct) ?? [];
        return UpdateSelector.SelectUpdate(releases.Where(r => r.Tag is not null).Select(ToInfo), installedVersion, includePrerelease, preview);
    }

    private static ReleaseInfo ToInfo(Release r)
    {
        Asset? msi = r.Assets?.FirstOrDefault(a => a.Name?.EndsWith(".msi", StringComparison.OrdinalIgnoreCase) == true && a.Url is not null);
        string? digest = msi?.Digest;
        string? sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : null;
        return new ReleaseInfo(r.Tag!, r.Name ?? r.Tag!, r.Prerelease, r.Draft, r.HtmlUrl ?? "", r.Body ?? "",
            r.PublishedAt ?? DateTimeOffset.MinValue, msi?.Url, sha, msi?.Size ?? 0);
    }
}
