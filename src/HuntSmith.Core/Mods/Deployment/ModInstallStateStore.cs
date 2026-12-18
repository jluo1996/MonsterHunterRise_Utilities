using HuntSmith.Core.Catalog;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HuntSmith.Core.Mods.Deployment;

public sealed record InstalledModFile(string RelativePath, string Sha256);

public sealed record InstalledModState(
    string GameId,
    string InstallationPath,
    string ModId,
    string Version,
    IReadOnlyList<InstalledModFile> Files);

public sealed class ModInstallStateStore(string path)
{
    private readonly object _gate = new();
    private readonly string _path = Path.GetFullPath(path);

    public InstalledModState? Get(GameInstallation installation, ModItemModel mod)
    {
        lock (_gate)
        {
            return Read().FirstOrDefault(state => Matches(state, installation, mod));
        }
    }

    public void Save(GameInstallation installation, ModItemModel mod, IReadOnlyList<InstalledModFile> files)
    {
        lock (_gate)
        {
            List<InstalledModState> states = Read();
            states.RemoveAll(state => Matches(state, installation, mod));
            states.Add(new(installation.GameId, NormalizePath(installation.RootPath), mod.Id, mod.Version, files));
            Write(states);
        }
    }

    public void Remove(GameInstallation installation, ModItemModel mod)
    {
        lock (_gate)
        {
            List<InstalledModState> states = Read();
            if (states.RemoveAll(state => Matches(state, installation, mod)) > 0)
            {
                Write(states);
            }
        }
    }

    public string BackUpLegacyFiles(GameInstallation installation, ModItemModel mod,
        IReadOnlyList<(string RelativePath, string SourcePath)> files)
    {
        lock (_gate)
        {
            string installationKey = Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes(NormalizePath(installation.RootPath))));
            string parent = Path.Combine(Path.GetDirectoryName(_path)!, "mod-backups",
                installation.GameId, installationKey, mod.Id);
            _ = Directory.CreateDirectory(parent);
            string backupRoot = Path.Combine(parent,
                $"{DateTime.UtcNow:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(backupRoot);

            foreach ((string relativePath, string sourcePath) in files)
            {
                string destination = FileDeployment.Resolve(backupRoot, relativePath);
                _ = Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(sourcePath, destination);
            }

            File.WriteAllText(Path.Combine(backupRoot, "backup-info.json"),
                JsonSerializer.Serialize(new
                {
                    installation.GameId,
                    installation.RootPath,
                    mod.Id,
                    mod.Version,
                    CreatedUtc = DateTime.UtcNow,
                    Files = files.Select(file => file.RelativePath).ToArray()
                }, JsonOptions));
            return backupRoot;
        }
    }

    private List<InstalledModState> Read()
    {
        if (!File.Exists(_path))
        {
            return [];
        }

        using FileStream stream = File.OpenRead(_path);
        return JsonSerializer.Deserialize<List<InstalledModState>>(stream, JsonOptions)
            ?? throw new InvalidDataException($"Invalid mod installation state: {_path}");
    }

    private void Write(List<InstalledModState> states)
    {
        string directory = Path.GetDirectoryName(_path)!;
        _ = Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            using (FileStream stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, states, JsonOptions);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, _path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static bool Matches(InstalledModState state, GameInstallation installation, ModItemModel mod)
    {
        return state.GameId == installation.GameId && state.ModId == mod.Id &&
            string.Equals(NormalizePath(state.InstallationPath), NormalizePath(installation.RootPath),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    private static string NormalizePath(string path)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static JsonSerializerOptions JsonOptions { get; } = new()
    {
        WriteIndented = true
    };
}
