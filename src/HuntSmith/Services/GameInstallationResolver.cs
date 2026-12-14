using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using System.Diagnostics;
using System.IO;

namespace HuntSmith.Services;

public sealed class GameInstallationResolver(IReadOnlyDictionary<string, string> executables) : IGameOperationGuard
{
    public GameInstallation? Resolve(string gameId, string folder)
    {
        if (!executables.TryGetValue(gameId, out string? executable) ||
            string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder))
        {
            return null;
        }

        try
        {
            string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
            return File.Exists(Path.Combine(root, executable))
                ? new(gameId, root.ToUpperInvariant(), root) : null;
        }
        catch (ArgumentException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (PathTooLongException) { return null; }
    }

    public Task<string?> GetBlockReasonAsync(GameInstallation installation, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Resolve(installation.GameId, installation.RootPath) is null
            ? Task.FromResult<string?>("The selected game folder is no longer valid.")
            : Task.FromResult<string?>(IsGameRunning(installation.GameId) ? "Close the game before changing mods." : null);
    }

    public bool IsGameRunning(string gameId)
    {
        Process[] processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executables[gameId]));
        try
        {
            return processes.Length > 0;
        }
        finally
        {
            foreach (Process process in processes)
            {
                process.Dispose();
            }
        }
    }
}
