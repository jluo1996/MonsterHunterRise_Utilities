using System.IO;

namespace HuntSmith.Services;

public sealed class RiseSteamBackupService(Func<string?> steamPath, Func<bool> isGameRunning) : IGameBackupService
{
    public Task<BackupResult> BackupAsync(string backupRoot, CancellationToken cancellationToken)
    {
        return Task.Run(() => Backup(backupRoot, cancellationToken), cancellationToken);
    }

    private BackupResult Backup(string root, CancellationToken ct)
    {
        if (isGameRunning())
        {
            return new("Close Monster Hunter Rise before backing up save data.");
        }

        string? steam = steamPath();
        if (string.IsNullOrWhiteSpace(steam))
        {
            return new("Steam installation not found.");
        }

        DirectoryInfo userdata = new(Path.Combine(steam, "userdata"));
        if (!userdata.Exists)
        {
            return new("Steam user data folder not found.");
        }

        DirectoryInfo[] saves = userdata.EnumerateDirectories()
            .Where(user => user.Name.All(char.IsAsciiDigit))
            .Where(user => (user.Attributes & FileAttributes.ReparsePoint) == 0)
            .Select(user => new DirectoryInfo(Path.Combine(user.FullName, "1446780")))
            .Where(save => save.Exists).ToArray();
        if (saves.Length == 0)
        {
            return new("No Monster Hunter Rise save data found.");
        }

        string name = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}";
        string staging = Path.Combine(root, $".incomplete-{name}");
        string destination = Path.Combine(root, name);
        _ = Directory.CreateDirectory(staging);
        try
        {
            foreach (DirectoryInfo? save in saves)
            {
                Copy(save, Path.Combine(staging, save.Parent!.Name), ct);
            }

            ct.ThrowIfCancellationRequested();
            if (isGameRunning())
            {
                return new("Monster Hunter Rise started during backup. Close it and retry.");
            }

            Directory.Move(staging, destination);
            return new($"Save data backed up to {destination}", destination);
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    private static void Copy(DirectoryInfo source, string destination, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Check(source);
        _ = Directory.CreateDirectory(destination);
        foreach (FileSystemInfo entry in source.EnumerateFileSystemInfos())
        {
            ct.ThrowIfCancellationRequested();
            Check(entry);
            string target = Path.Combine(destination, entry.Name);
            if (entry is DirectoryInfo directory)
            {
                Copy(directory, target, ct);
            }
            else
            {
                File.Copy(entry.FullName, target);
            }
        }
    }

    private static void Check(FileSystemInfo entry)
    {
        if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new IOException($"Cannot back up a linked save entry: {entry.FullName}");
        }
    }
}
