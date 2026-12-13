using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;

namespace HuntSmith.Core.Mods.Rise;

internal class RisePayloadHandler(Func<PayloadFile[]>[] variants) : IModHandler
{
    public Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        bool partial = false;
        foreach (Func<PayloadFile[]> variant in variants)
        {
            PayloadFile[] files = variant();
            int count = files.Count(file => FileDeployment.Attributes(Target(context, file)) is { } attributes &&
                !attributes.HasFlag(FileAttributes.Directory));
            if (count == files.Length)
            {
                return Task.FromResult(ModInstallationStatus.Installed);
            }

            partial |= count > 0;
        }
        return Task.FromResult(partial ? ModInstallationStatus.Partial : ModInstallationStatus.NotInstalled);
    }

    public virtual Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
    {
        return DeployAsync(context, variants[0], ct);
    }

    protected async Task<ModOperationResult> DeployAsync(ModOperationContext context, Func<PayloadFile[]> load, CancellationToken ct)
    {
        List<(string Target, PayloadFile File)> missing = [];
        foreach (PayloadFile file in load())
        {
            ct.ThrowIfCancellationRequested();
            string target = Target(context, file);
            if (FileDeployment.Attributes(target) is not { } attributes)
            {
                missing.Add((target, file));
            }
            else if (attributes.HasFlag(FileAttributes.Directory) || !await FileDeployment.MatchesAsync(target, file, ct))
            {
                return new(ModOperationCode.Blocked, $"Destination conflicts with {file.RelativePath}.");
            }
        }

        foreach ((string? target, PayloadFile? file) in missing)
        {
            ct.ThrowIfCancellationRequested();
            string directory = Path.GetDirectoryName(target)!;
            _ = Directory.CreateDirectory(directory);
            string temp = Path.Combine(directory, Path.GetRandomFileName());
            try
            {
                await using (FileStream output = new(temp, FileMode.CreateNew, FileAccess.Write))
                await using (Stream source = file.Open())
                {
                    await source.CopyToAsync(output, ct);
                }

                File.Move(temp, target);
            }
            finally { File.Delete(temp); }
        }
        return new(ModOperationCode.Succeeded, null);
    }

    protected virtual IEnumerable<PayloadFile> UninstallPayloads()
    {
        return variants.SelectMany(load => load());
    }

    public async Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct)
    {
        List<string> remove = [];
        bool blocked = false;
        foreach (IGrouping<string, PayloadFile> group in UninstallPayloads().GroupBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            string target = Target(context, group.First());
            if (FileDeployment.Attributes(target) is not { } attributes)
            {
                continue;
            }

            bool matches = false;
            if (!attributes.HasFlag(FileAttributes.Directory))
            {
                foreach (PayloadFile? candidate in group)
                {
                    if (await FileDeployment.MatchesAsync(target, candidate, ct))
                    {
                        matches = true;
                        break;
                    }
                }
            }

            if (matches)
            {
                remove.Add(target);
            }
            else
            {
                blocked = true;
            }
        }
        foreach (string target in remove)
        {
            ct.ThrowIfCancellationRequested();
            File.Delete(target);
        }
        return blocked ? new(ModOperationCode.Blocked, "Conflicting destination files were left in place.") :
            new(ModOperationCode.Succeeded, null);
    }

    private static string Target(ModOperationContext context, PayloadFile file)
    {
        string root = context.Installation.RootPath;
        return !Directory.Exists(root)
            ? throw new DirectoryNotFoundException("The selected game installation is unavailable.")
            : FileDeployment.Resolve(root, file.RelativePath);
    }
}
