using System.Text.RegularExpressions;

namespace HuntSmith.Core.Updates;

public static partial class UpdateSelector
{
    [GeneratedRegex(@"^v?(\d+)\.(\d+)\.(\d+)(?:\.\d+)?(?:-.+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex VersionPattern();

    public static bool TryParseVersion(string text, out Version version)
    {
        Match m = VersionPattern().Match(text?.Trim() ?? "");
        if (m.Success
            && int.TryParse(m.Groups[1].Value, out int major)
            && int.TryParse(m.Groups[2].Value, out int minor)
            && int.TryParse(m.Groups[3].Value, out int build))
        {
            version = new Version(major, minor, build);
            return true;
        }
        version = new Version(0, 0, 0);
        return false;
    }

    public static ReleaseInfo? SelectUpdate(IEnumerable<ReleaseInfo> releases, string installedVersion, bool includePrerelease, bool preview = false)
    {
        if (!TryParseVersion(installedVersion, out Version installed) && !preview)
        {
            return null;
        }

        ReleaseInfo? best = null;
        Version? bestVersion = preview ? null : installed;
        foreach (ReleaseInfo release in releases)
        {
            if (release.Draft || release.MsiUrl is null || (release.Prerelease && !includePrerelease)
                || !TryParseVersion(release.Tag, out Version candidate))
            {
                continue;
            }
            if (bestVersion is null || candidate > bestVersion)
            {
                best = release;
                bestVersion = candidate;
            }
        }
        return best;
    }
}
