namespace HuntSmith.Services;

public interface IGameBackupService
{
    Task<BackupResult> BackupAsync(string backupRoot, CancellationToken cancellationToken);
}

public sealed record BackupResult(string Message, string? Location = null);
