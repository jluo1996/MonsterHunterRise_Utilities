namespace HuntSmith.Core.Updates;

public sealed record ReleaseInfo(
    string Tag,
    string Name,
    bool Prerelease,
    bool Draft,
    string HtmlUrl,
    string Body,
    DateTimeOffset PublishedAt,
    string? MsiUrl,
    string? MsiSha256,
    long MsiSize);
