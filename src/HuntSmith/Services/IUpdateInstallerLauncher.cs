namespace HuntSmith.Services;

public interface IUpdateInstallerLauncher
{
    /// <summary>Starts the installer elevated. Returns false when the user declined the elevation prompt.</summary>
    bool Launch(string msiPath);
}
