using HuntSmith.Core.Updates;
using Xunit;

namespace HuntSmith.Tests;

public class UpdateSelectorTests
{
    private static ReleaseInfo Rel(string tag, bool pre = false, bool draft = false, string? msi = "https://x/a.msi")
    {
        return new(tag, tag, pre, draft, "https://x/" + tag, "", DateTimeOffset.UnixEpoch, msi, null, 0);
    }

    [Theory]
    [InlineData("v3.0.12-nightly", "3.0.12")]
    [InlineData("3.0.10.2", "3.0.10")]
    [InlineData("v2.68.1.1", "2.68.1")]
    public void ParsesFirstThreeParts(string text, string expected)
    {
        Assert.True(UpdateSelector.TryParseVersion(text, out Version v));
        Assert.Equal(Version.Parse(expected), v);
    }

    [Fact]
    public void RejectsUnparsableTag()
    {
        Assert.False(UpdateSelector.TryParseVersion("latest", out _));
    }

    [Fact]
    public void StableChannelIgnoresPrereleases()
    {
        ReleaseInfo[] list = [Rel("v3.0.12-nightly", pre: true), Rel("v3.0.9")];
        Assert.Null(UpdateSelector.SelectUpdate(list, "3.0.10.1", false));
    }

    [Fact]
    public void PrereleaseChannelOffersNewerNightly()
    {
        ReleaseInfo[] list = [Rel("v3.0.12-nightly", pre: true), Rel("v3.0.9")];
        Assert.Equal("v3.0.12-nightly", UpdateSelector.SelectUpdate(list, "3.0.10.1", true)?.Tag);
    }

    [Fact]
    public void SameVersionIsNotNewer()
    {
        Assert.Null(UpdateSelector.SelectUpdate([Rel("v3.0.12-nightly", pre: true)], "3.0.12.1", true));
    }

    [Fact]
    public void PreviewOffersHighestEligibleReleaseEvenWhenInstalledIsNewer()
    {
        ReleaseInfo[] releases = [Rel("v3.0.10"), Rel("v3.0.12-nightly", pre: true), Rel("v4.0.0", msi: null)];
        Assert.Equal("v3.0.10", UpdateSelector.SelectUpdate(releases, "9.0.0", false, preview: true)?.Tag);
        Assert.Equal("v3.0.12-nightly", UpdateSelector.SelectUpdate(releases, "9.0.0", true, preview: true)?.Tag);
    }

    [Fact]
    public void NeverDowngrades()
    {
        Assert.Null(UpdateSelector.SelectUpdate([Rel("v3.0.12-nightly", pre: true)], "3.1.0", true));
    }

    [Fact]
    public void IgnoresNoMsiDraftAndBadTag()
    {
        ReleaseInfo[] list = [Rel("v9.0.0", msi: null), Rel("v9.0.1", draft: true), Rel("latest")];
        Assert.Null(UpdateSelector.SelectUpdate(list, "3.0.1", true));
    }

    [Fact]
    public void HighestNewerVersionWins()
    {
        ReleaseInfo[] list = [Rel("v3.0.11-nightly", pre: true), Rel("v3.0.14-nightly", pre: true), Rel("v3.0.12")];
        Assert.Equal("v3.0.14-nightly", UpdateSelector.SelectUpdate(list, "3.0.10", true)?.Tag);
    }

    [Fact]
    public void UnparsableInstalledVersionOffersNothing()
    {
        Assert.Null(UpdateSelector.SelectUpdate([Rel("v3.0.12")], "Unknown", true));
    }
}
