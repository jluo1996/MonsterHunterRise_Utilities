namespace HuntSmith.Services;

public interface IGameInstallationDetector
{
    Task<string?> FindFolderAsync(CancellationToken cancellationToken);
}
