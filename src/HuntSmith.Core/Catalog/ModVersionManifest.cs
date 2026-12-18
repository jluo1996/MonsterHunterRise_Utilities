using System.Text.Json;

namespace HuntSmith.Core.Catalog;

public sealed class ModVersionManifest
{
    private readonly Dictionary<string, string> _versions;
    private readonly HashSet<string> _used = new(StringComparer.Ordinal);

    private ModVersionManifest(Dictionary<string, string> versions)
    {
        _versions = versions;
    }

    public static ModVersionManifest Load(string resourceRoot)
    {
        string path = Path.Combine(Path.GetFullPath(resourceRoot), "mod-versions.json");
        using FileStream stream = File.OpenRead(path);
        ManifestDocument manifest = JsonSerializer.Deserialize<ManifestDocument>(stream)
            ?? throw new InvalidDataException($"Invalid mod version manifest: {path}");
        if (manifest.SchemaVersion != 1 || manifest.Mods is null)
        {
            throw new InvalidDataException($"Unsupported mod version manifest: {path}");
        }

        Dictionary<string, string> versions = new(StringComparer.Ordinal);
        foreach ((string? id, string? version) in manifest.Mods)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(version) ||
                !ModVersion.TryParse(version, out _ ) || !versions.TryAdd(id, version))
            {
                throw new InvalidDataException($"Invalid mod version entry in {path}: {id}.");
            }
        }

        return new(versions);
    }

    public string GetVersion(string modId)
    {
        if (!_versions.TryGetValue(modId, out string? version))
        {
            throw new InvalidDataException($"Missing version for mod {modId}.");
        }

        _used.Add(modId);
        return version;
    }

    public void ValidateAllUsed()
    {
        string[] unused = _versions.Keys.Except(_used, StringComparer.Ordinal).ToArray();
        if (unused.Length > 0)
        {
            throw new InvalidDataException($"Version manifest contains unregistered mods: {string.Join(", ", unused)}.");
        }
    }

    private sealed class ManifestDocument
    {
        public int SchemaVersion { get; init; }
        public Dictionary<string, string>? Mods { get; init; }
    }
}

public static class ModVersion
{
    public static bool TryParse(string value, out Version version)
    {
        if (Version.TryParse(value, out Version? parsed) &&
            parsed.Major >= 0 && parsed.Minor >= 0 && parsed.Build >= -1 && parsed.Revision >= -1)
        {
            version = parsed;
            return true;
        }

        version = new Version(0, 0);
        return false;
    }

    public static int Compare(string left, string right)
    {
        if (!TryParse(left, out Version leftVersion) || !TryParse(right, out Version rightVersion))
        {
            throw new InvalidDataException("A mod version is invalid.");
        }

        int[] leftParts = [leftVersion.Major, leftVersion.Minor, Math.Max(0, leftVersion.Build), Math.Max(0, leftVersion.Revision)];
        int[] rightParts = [rightVersion.Major, rightVersion.Minor, Math.Max(0, rightVersion.Build), Math.Max(0, rightVersion.Revision)];
        for (int i = 0; i < leftParts.Length; i++)
        {
            int comparison = leftParts[i].CompareTo(rightParts[i]);
            if (comparison != 0)
            {
                return comparison;
            }
        }

        return 0;
    }
}
