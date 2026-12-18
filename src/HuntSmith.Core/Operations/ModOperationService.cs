using HuntSmith.Core.Catalog;
using Microsoft.Extensions.Logging;

namespace HuntSmith.Core.Operations;

public sealed class ModOperationService(
    GameModCatalog catalog,
    IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers,
    ILogger<ModOperationService> logger,
    IGameOperationGuard guard)
{
    private readonly Dictionary<(string, string), IModHandler> _handlers = new(handlers);
    private int _writing;

    public async Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Resolve(context) is { } handler
            ? await CheckAsync(handler, context, ct).ConfigureAwait(false)
            : ModInstallationStatus.Unknown;
    }

    public string? GetInstalledVersion(ModOperationContext context)
    {
        if (Resolve(context) is not { } handler)
        {
            return null;
        }

        try
        {
            return handler.GetInstalledVersion(context);
        }
        catch (Exception ex)
        {
            LogFailure(ex, context, "GetInstalledVersion");
            return null;
        }
    }

    public Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
    {
        return WriteAsync(context, "Install", handler => handler.InstallAsync(context, ct), ct, checkPrerequisites: true);
    }

    public Task<ModOperationResult> InstallAsync<TOptions>(ModOperationContext context, TOptions options,
        CancellationToken ct) where TOptions : notnull
    {
        return WriteAsync(context, "Install", async handler =>
            {
                if (options is null || handler is not IConfigurableMod<TOptions> configurable)
                {
                    return new(ModOperationCode.Blocked, "This mod does not accept the supplied configuration.");
                }

                IReadOnlyList<string> errors = configurable.Validate(options);
                return errors.Count == 0
                    ? await configurable.InstallAsync(context, options, ct).ConfigureAwait(false)
                    : new(ModOperationCode.Blocked, string.Join(Environment.NewLine, errors));
            }, ct, checkPrerequisites: true);
    }

    public Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct)
    {
        return WriteAsync(context, "Uninstall", handler => handler.UninstallAsync(context, ct), ct);
    }

    // Cancellation stops orchestration; it does not roll back handler changes.
    private async Task<ModOperationResult> WriteAsync(ModOperationContext context, string operation,
        Func<IModHandler, Task<ModOperationResult>> write, CancellationToken ct, bool checkPrerequisites = false)
    {
        ct.ThrowIfCancellationRequested();
        if (Interlocked.CompareExchange(ref _writing, 1, 0) != 0)
        {
            return new(ModOperationCode.Busy, "Another mod operation is running.");
        }

        try
        {
            if (Resolve(context) is not { } handler)
            {
                return Blocked();
            }

            bool attempted = false;
            ModOperationResult result;
            try
            {
                string? reason = await guard.GetBlockReasonAsync(context.Installation, ct).ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
                if (reason is not null)
                {
                    return new(ModOperationCode.Blocked, reason);
                }

                if (checkPrerequisites &&
                    await GetPrerequisiteBlockReasonAsync(context, ct).ConfigureAwait(false) is { } prerequisiteReason)
                {
                    return new(ModOperationCode.Blocked, prerequisiteReason);
                }

                attempted = true;
                result = await write(handler).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                LogFailure(ex, context, operation);
                result = new(ModOperationCode.Failed, "The mod operation failed. See the log for details.");
            }

            ct.ThrowIfCancellationRequested();
            if (attempted && result.Code is ModOperationCode.Succeeded or ModOperationCode.Failed)
            {
                result = result with { Status = await CheckAsync(handler, context, ct).ConfigureAwait(false) };
            }

            return result;
        }
        finally
        {
            Volatile.Write(ref _writing, 0);
        }
    }

    private async Task<string?> GetPrerequisiteBlockReasonAsync(ModOperationContext context, CancellationToken ct)
    {
        IReadOnlyList<ModItemModel> mods = catalog.GetMods(context.Mod.GameId);
        ModItemModel mod = mods.First(entry => entry.Id == context.Mod.Id);
        List<string> missing = [];
        foreach (string? id in mod.PrerequisiteIds.Distinct(StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            ModItemModel? prerequisite = mods.FirstOrDefault(entry => entry.Id == id);
            if (id == mod.Id || prerequisite is null || !_handlers.TryGetValue((mod.GameId, id), out IModHandler? handler))
            {
                return $"Invalid prerequisite registration for {mod.Name}: {id}.";
            }

            ModInstallationStatus status = await CheckAsync(handler, context with { Mod = prerequisite }, ct).ConfigureAwait(false);
            if (status is not (ModInstallationStatus.Installed or ModInstallationStatus.UpdateAvailable
                or ModInstallationStatus.NewerVersion))
            {
                missing.Add(prerequisite.Name);
            }
        }

        return missing.Count == 0 ? null : $"Install these prerequisites first: {string.Join(", ", missing)}.";
    }

    private async Task<ModInstallationStatus> CheckAsync(IModHandler handler, ModOperationContext context,
        CancellationToken ct)
    {
        try
        {
            ct.ThrowIfCancellationRequested();
            ModInstallationStatus status = await handler.CheckInstallationStatusAsync(context, ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return status;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            LogFailure(ex, context, "CheckInstallationStatus");
            return ModInstallationStatus.Unknown;
        }
    }

    private void LogFailure(Exception exception, ModOperationContext context, string operation)
    {
        logger.LogError(exception, "{Operation} failed for {GameId}/{ModId} on installation {InstallationId}",
                operation, context.Mod.GameId, context.Mod.Id, context.Installation.InstallationId);
    }

    private IModHandler? Resolve(ModOperationContext context)
    {
        (GameInstallation? installation, ModItemModel? mod) = context;
        if (installation.GameId == mod.GameId &&
            catalog.GetMods(mod.GameId).Any(entry => entry.Id == mod.Id) &&
            _handlers.TryGetValue((mod.GameId, mod.Id), out IModHandler? handler))
        {
            return handler;
        }

        logger.LogWarning("No matching mod registration for {GameId}/{ModId} on installation {InstallationId}",
            mod.GameId, mod.Id, installation.InstallationId);
        return null;
    }

    private static ModOperationResult Blocked()
    {
        return new(ModOperationCode.Blocked,
        "This mod is not registered for the target installation.");
    }
}
