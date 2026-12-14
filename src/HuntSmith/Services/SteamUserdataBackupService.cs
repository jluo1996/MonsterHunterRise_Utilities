using System.IO;

namespace HuntSmith.Services;

public sealed class SteamUserdataBackupService(Func<string?> steamPath, Func<bool> isGameRunning,
    string gameName, string steamAppId, string? saveSubdirectory = null) : IGameBackupService
{
    public Task<BackupResult> BackupAsync(string backupRoot, CancellationToken cancellationToken)
    {
        return Task.Run(() => Backup(backupRoot, cancellationToken), cancellationToken);
    }

    private BackupResult Backup(string root, CancellationToken ct)
    {
        if (isGameRunning())
        {
            return new($"Close {gameName} before backing up save data.");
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

        List<(string UserId, DirectoryInfo Save)> saves = [];
        foreach (DirectoryInfo user in userdata.EnumerateDirectories())
        {
            ct.ThrowIfCancellationRequested();
            if (!user.Name.All(char.IsAsciiDigit) || (user.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                continue;
            }

            DirectoryInfo app = new(Path.Combine(user.FullName, steamAppId));
            if (!app.Exists)
            {
                continue;
            }
            Check(app);

            DirectoryInfo save = new(saveSubdirectory is null
                ? app.FullName : Path.Combine(app.FullName, saveSubdirectory));
            if (save.Exists)
            {
                saves.Add((user.Name, save));
            }
        }
        if (saves.Count == 0)
        {
            return new($"No {gameName} save data found.");
        }

        string name = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}";
        string staging = Path.Combine(root, $".incomplete-{name}");
        string destination = Path.Combine(root, name);
        _ = Directory.CreateDirectory(staging);
        try
        {
            foreach ((string userId, DirectoryInfo save) in saves)
            {
                string destinationPath = Path.Combine(staging, userId);
                if (saveSubdirectory is not null)
                {
                    destinationPath = Path.Combine(destinationPath, saveSubdirectory);
                }
                Copy(save, destinationPath, ct);
            }

            ct.ThrowIfCancellationRequested();
            if (isGameRunning())
            {
                return new($"{gameName} started during backup. Close it and retry.");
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
