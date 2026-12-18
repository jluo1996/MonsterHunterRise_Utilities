namespace HuntSmith.Core.Operations;

public enum ModInstallationStatus
{
    NotInstalled,
    Installed,
    UpdateAvailable,
    Modified,
    Legacy,
    NewerVersion,
    Partial,
    Unknown
}
public enum ModOperationCode { Succeeded, Blocked, Busy, Failed }

public sealed record ModOperationResult(ModOperationCode Code, string? Message,
    ModInstallationStatus Status = ModInstallationStatus.Unknown);
