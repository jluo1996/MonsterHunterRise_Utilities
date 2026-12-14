namespace HuntSmith.Core.Operations;

public interface IModHandler
{
    Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context, CancellationToken ct);
    Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct);
    Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct);
}
