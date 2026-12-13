namespace HuntSmith.Core.Operations;

public interface IConfigurableMod<TOptions> where TOptions : notnull
{
    TOptions CreateDefaults();
    IReadOnlyList<string> Validate(TOptions options);
    Task<ModOperationResult> InstallAsync(ModOperationContext context, TOptions options, CancellationToken ct);
}
