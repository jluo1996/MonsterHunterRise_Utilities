using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;

namespace HuntSmith.Core.Mods.Deployment;

internal class PayloadHandler(Func<PayloadFile[]>[] variants, ModInstallStateStore? stateStore = null) : IModHandler
{
    public string? GetInstalledVersion(ModOperationContext context)
    {
        return stateStore?.Get(context.Installation, context.Mod)?.Version;
    }

    public async Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        PayloadFile[][] payloads = variants.Select(variant => variant()).ToArray();
        InstalledModState? installed = stateStore?.Get(context.Installation, context.Mod);
        foreach (PayloadFile[] files in payloads)
        {
            bool matches = true;
            foreach (PayloadFile file in files)
            {
                ct.ThrowIfCancellationRequested();
                string target = Target(context, file);
                if (FileDeployment.Attributes(target) is not { } attributes ||
                    attributes.HasFlag(FileAttributes.Directory) ||
                    !await FileDeployment.MatchesAsync(target, file, ct).ConfigureAwait(false))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                if (stateStore is null)
                {
                    return ModInstallationStatus.Installed;
                }

                if (installed is null)
                {
                    await SaveCurrentStateAsync(context, files, ct).ConfigureAwait(false);
                    return ModInstallationStatus.Installed;
                }

                int versionComparison = ModVersion.Compare(context.Mod.Version, installed.Version);
                return versionComparison > 0 ? ModInstallationStatus.UpdateAvailable
                    : versionComparison < 0 ? ModInstallationStatus.NewerVersion
                    : await StateFilesMatchAsync(context, installed, ct).ConfigureAwait(false)
                        ? ModInstallationStatus.Installed
                        : ModInstallationStatus.Modified;
            }
        }

        if (installed is not null)
        {
            if (!await StateFilesMatchAsync(context, installed, ct).ConfigureAwait(false))
            {
                return ModInstallationStatus.Modified;
            }

            int comparison = ModVersion.Compare(context.Mod.Version, installed.Version);
            return comparison > 0 ? ModInstallationStatus.UpdateAvailable
                : comparison < 0 ? ModInstallationStatus.NewerVersion
                : ModInstallationStatus.Modified;
        }

        bool hasExistingFiles = payloads.SelectMany(files => files)
            .Any(file => FileDeployment.Attributes(Target(context, file)) is { } attributes &&
                !attributes.HasFlag(FileAttributes.Directory));
        return hasExistingFiles ? ModInstallationStatus.Legacy : ModInstallationStatus.NotInstalled;
    }

    public virtual Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
    {
        return DeployAsync(context, variants[0], ct);
    }

    protected async Task<ModOperationResult> DeployAsync(ModOperationContext context, Func<PayloadFile[]> load, CancellationToken ct)
    {
        PayloadFile[] payload = load();
        if (stateStore is not null)
        {
            return await DeployTrackedAsync(context, payload, ct).ConfigureAwait(false);
        }

        List<(string Target, PayloadFile File)> missing = [];
        foreach (PayloadFile file in payload)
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

    private async Task<ModOperationResult> DeployTrackedAsync(
        ModOperationContext context, PayloadFile[] payload, CancellationToken ct)
    {
        InstalledModState? previous = stateStore!.Get(context.Installation, context.Mod);
        Dictionary<string, InstalledModFile> owned = (previous?.Files ?? [])
            .ToDictionary(file => file.RelativePath, StringComparer.OrdinalIgnoreCase);

        if (previous is not null &&
            !await PreviousFilesAreSafeToUpdateAsync(context, previous, payload, ct).ConfigureAwait(false))
        {
            return new(ModOperationCode.Blocked, "Installed mod files were modified; resolve the conflicts before updating.");
        }

        HashSet<string> newPaths = payload.Select(file => file.RelativePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<(string RelativePath, string SourcePath)> legacyConflicts = [];
        foreach (PayloadFile file in payload)
        {
            ct.ThrowIfCancellationRequested();
            string target = Target(context, file);
            if (FileDeployment.Attributes(target) is not { } attributes)
            {
                continue;
            }

            if (attributes.HasFlag(FileAttributes.Directory))
            {
                return new(ModOperationCode.Blocked, $"Destination conflicts with {file.RelativePath}.");
            }

            if (!owned.ContainsKey(file.RelativePath) &&
                !await FileDeployment.MatchesAsync(target, file, ct).ConfigureAwait(false))
            {
                if (previous is not null)
                {
                    return new(ModOperationCode.Blocked, $"Destination conflicts with {file.RelativePath}.");
                }

                legacyConflicts.Add((file.RelativePath, target));
            }
        }

        List<string> temporaryFiles = [];
        List<(string Target, string Temporary)> replacements = [];
        List<(string Target, FileAttributes? Attributes, string? Backup)> backups = [];
        try
        {
            List<InstalledModFile> newFiles = [];
            foreach (PayloadFile file in payload)
            {
                ct.ThrowIfCancellationRequested();
                string target = Target(context, file);
                string directory = Path.GetDirectoryName(target)!;
                _ = Directory.CreateDirectory(directory);
                string temporary = Path.Combine(directory, Path.GetRandomFileName());
                temporaryFiles.Add(temporary);
                await using (FileStream output = new(temporary, FileMode.CreateNew, FileAccess.Write))
                await using (Stream source = file.Open())
                {
                    await source.CopyToAsync(output, ct).ConfigureAwait(false);
                }

                string hash = await ModPayloadHash.HashFileAsync(temporary, ct).ConfigureAwait(false);
                newFiles.Add(new(file.RelativePath, hash));
                if (FileDeployment.Attributes(target) is null ||
                    !await FileDeployment.MatchesAsync(target, new(file.RelativePath, temporary), ct).ConfigureAwait(false))
                {
                    replacements.Add((target, temporary));
                }
            }

            string? backupPath = legacyConflicts.Count > 0
                ? stateStore.BackUpLegacyFiles(context.Installation, context.Mod, legacyConflicts)
                : null;

            List<string> deletions = [];
            if (previous is not null)
            {
                foreach (InstalledModFile oldFile in previous.Files.Where(file => !newPaths.Contains(file.RelativePath)))
                {
                    ct.ThrowIfCancellationRequested();
                    string target = FileDeployment.Resolve(context.Installation.RootPath, oldFile.RelativePath);
                    if (FileDeployment.Attributes(target) is { } attributes &&
                        !attributes.HasFlag(FileAttributes.Directory))
                    {
                        deletions.Add(target);
                    }
                }
            }

            foreach ((string target, _) in replacements)
            {
                ct.ThrowIfCancellationRequested();
                FileAttributes? attributes = FileDeployment.Attributes(target);
                string? backup = null;
                if (attributes is not null)
                {
                    backup = Path.Combine(Path.GetDirectoryName(target)!, Path.GetRandomFileName());
                    temporaryFiles.Add(backup);
                    File.Copy(target, backup);
                }

                backups.Add((target, attributes, backup));
            }

            foreach (string target in deletions)
            {
                ct.ThrowIfCancellationRequested();
                FileAttributes? attributes = FileDeployment.Attributes(target);
                string? backup = null;
                if (attributes is not null)
                {
                    backup = Path.Combine(Path.GetDirectoryName(target)!, Path.GetRandomFileName());
                    temporaryFiles.Add(backup);
                    File.Copy(target, backup);
                }

                backups.Add((target, attributes, backup));
            }

            try
            {
                foreach ((string target, string temporary) in replacements)
                {
                    ct.ThrowIfCancellationRequested();
                    File.Move(temporary, target, overwrite: true);
                }

                foreach (string target in deletions)
                {
                    ct.ThrowIfCancellationRequested();
                    File.Delete(target);
                }

                ct.ThrowIfCancellationRequested();
                stateStore.Save(context.Installation, context.Mod, newFiles);
            }
            catch (Exception deploymentError)
            {
                List<Exception> rollbackErrors = [];
                foreach ((string target, FileAttributes? attributes, string? backup) in backups.AsEnumerable().Reverse())
                {
                    try
                    {
                        if (backup is not null)
                        {
                            File.Copy(backup, target, overwrite: true);
                            if (attributes is { } originalAttributes)
                            {
                                File.SetAttributes(target, originalAttributes);
                            }
                        }
                        else if (FileDeployment.Attributes(target) is { } currentAttributes &&
                            !currentAttributes.HasFlag(FileAttributes.Directory))
                        {
                            File.Delete(target);
                        }
                    }
                    catch (Exception rollbackError)
                    {
                        rollbackErrors.Add(rollbackError);
                    }
                }

                if (rollbackErrors.Count > 0)
                {
                    throw new AggregateException("Deployment failed and rollback was incomplete.",
                        [deploymentError, .. rollbackErrors]);
                }

                throw;
            }

            return new(ModOperationCode.Succeeded,
                backupPath is null ? null : $"Existing files backed up to {backupPath}.");
        }
        finally
        {
            foreach (string temporary in temporaryFiles)
            {
                File.Delete(temporary);
            }
        }
    }

    private static async Task<bool> PreviousFilesAreSafeToUpdateAsync(
        ModOperationContext context, InstalledModState state, PayloadFile[] newPayload, CancellationToken ct)
    {
        Dictionary<string, PayloadFile> replacements = newPayload.ToDictionary(
            file => file.RelativePath, StringComparer.OrdinalIgnoreCase);
        foreach (InstalledModFile file in state.Files)
        {
            ct.ThrowIfCancellationRequested();
            string target = FileDeployment.Resolve(context.Installation.RootPath, file.RelativePath);
            if (FileDeployment.Attributes(target) is not { } attributes)
            {
                continue;
            }

            if (attributes.HasFlag(FileAttributes.Directory))
            {
                return false;
            }

            if (string.Equals(await ModPayloadHash.HashFileAsync(target, ct).ConfigureAwait(false),
                    file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!replacements.TryGetValue(file.RelativePath, out PayloadFile? replacement) ||
                !await FileDeployment.MatchesAsync(target, replacement, ct).ConfigureAwait(false))
            {
                return false;
            }
        }

        return state.Files.Count > 0;
    }

    private async Task SaveCurrentStateAsync(ModOperationContext context, PayloadFile[] files, CancellationToken ct)
    {
        List<InstalledModFile> installedFiles = [];
        foreach (PayloadFile file in files)
        {
            ct.ThrowIfCancellationRequested();
            await using Stream source = file.Open();
            installedFiles.Add(new(file.RelativePath, await ModPayloadHash.HashAsync(source, ct).ConfigureAwait(false)));
        }

        stateStore!.Save(context.Installation, context.Mod, installedFiles);
    }

    private static async Task<bool> StateFilesMatchAsync(
        ModOperationContext context, InstalledModState state, CancellationToken ct)
    {
        if (state.Files.Count == 0)
        {
            return false;
        }

        foreach (InstalledModFile file in state.Files)
        {
            ct.ThrowIfCancellationRequested();
            string target = FileDeployment.Resolve(context.Installation.RootPath, file.RelativePath);
            if (FileDeployment.Attributes(target) is not { } attributes ||
                attributes.HasFlag(FileAttributes.Directory) ||
                !string.Equals(await ModPayloadHash.HashFileAsync(target, ct).ConfigureAwait(false),
                    file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    protected virtual IEnumerable<PayloadFile> UninstallPayloads()
    {
        return variants.SelectMany(load => load());
    }

    public async Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct)
    {
        if (stateStore is not null && stateStore.Get(context.Installation, context.Mod) is { } installed)
        {
            foreach (InstalledModFile file in installed.Files)
            {
                ct.ThrowIfCancellationRequested();
                string target = FileDeployment.Resolve(context.Installation.RootPath, file.RelativePath);
                if (FileDeployment.Attributes(target) is not { } attributes)
                {
                    continue;
                }

                if (attributes.HasFlag(FileAttributes.Directory) ||
                    !string.Equals(await ModPayloadHash.HashFileAsync(target, ct).ConfigureAwait(false),
                        file.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    return new(ModOperationCode.Blocked, $"Modified file was left in place: {file.RelativePath}.");
                }
            }

            foreach (InstalledModFile file in installed.Files)
            {
                ct.ThrowIfCancellationRequested();
                string target = FileDeployment.Resolve(context.Installation.RootPath, file.RelativePath);
                if (FileDeployment.Attributes(target) is { } attributes && !attributes.HasFlag(FileAttributes.Directory))
                {
                    File.Delete(target);
                }
            }

            stateStore.Remove(context.Installation, context.Mod);
            return new(ModOperationCode.Succeeded, null);
        }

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
