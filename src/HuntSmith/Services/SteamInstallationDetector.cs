using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.RegularExpressions;

namespace HuntSmith.Services;

public sealed class SteamInstallationDetector(Func<string?> steamRoot, GameInstallationResolver resolver,
    string gameId, string steamAppId, ILogger<SteamInstallationDetector> logger) : IGameInstallationDetector
{
    public Task<string?> FindFolderAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => FindFolder(cancellationToken), cancellationToken);
    }

    private string? FindFolder(CancellationToken ct)
    {
        string? root = steamRoot();
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
        {
            return null;
        }

        string libraries = ReadMetadata(Path.Combine(root, "steamapps", "libraryfolders.vdf"));
        IEnumerable<string> roots = Values(libraries, "path").Prepend(root)
            .Where(Path.IsPathFullyQualified).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (string? library in roots)
        {
            ct.ThrowIfCancellationRequested();
            string apps = Path.Combine(library, "steamapps");
            string manifest = ReadMetadata(Path.Combine(apps, $"appmanifest_{steamAppId}.acf"));
            string? folder = Values(manifest, "installdir").FirstOrDefault();
            if (string.IsNullOrWhiteSpace(folder) || folder is "." or ".." ||
                folder.EndsWith('.') || folder.EndsWith(' ') ||
                folder.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                continue;
            }

            if (resolver.Resolve(gameId, Path.Combine(apps, "common", folder)) is { } target)
            {
                return target.RootPath;
            }
        }
        return null;
    }

    private string ReadMetadata(string path)
    {
        try { return File.ReadAllText(path); }
        catch (FileNotFoundException) { return ""; }
        catch (DirectoryNotFoundException) { return ""; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning(ex, "Could not read Steam metadata at {Path}", path);
            return "";
        }
    }

    private static IEnumerable<string> Values(string text, string key)
    {
        return Regex.Matches(text, "\"(?:\\\\.|[^\"\\\\])*\"|//[^\\r\\n]*|[{}]")
            .Select(match => match.Value).Where(token => !token.StartsWith("//", StringComparison.Ordinal))
            .Zip(Regex.Matches(text, "\"(?:\\\\.|[^\"\\\\])*\"|//[^\\r\\n]*|[{}]")
                .Select(match => match.Value).Where(token => !token.StartsWith("//", StringComparison.Ordinal)).Skip(1))
            .Where(pair => pair.First.Equals($"\"{key}\"", StringComparison.OrdinalIgnoreCase) && pair.Second.StartsWith('"'))
            .Select(pair => pair.Second[1..^1].Replace(@"\\", @"\").Replace("\\\"", "\""));
    }
}
