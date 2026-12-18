using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;

namespace HuntSmith.Core.Mods.Rise;

public enum DropRateVariant { Balanced, NotSoBalanced, Unbalanced }

public sealed record DropRatesOptions(DropRateVariant Variant);

internal sealed class DropRatesHandler(string root, ModInstallStateStore? stateStore)
    : PayloadHandler(Enum.GetValues<DropRateVariant>().Select(variant => new Func<PayloadFile[]>(() => Load(root, variant))).ToArray(),
        stateStore),
      IConfigurableMod<DropRatesOptions>
{
    public DropRatesOptions CreateDefaults()
    {
        return new(DropRateVariant.Balanced);
    }

    public IReadOnlyList<string> Validate(DropRatesOptions options)
    {
        return Enum.IsDefined(options.Variant) ? [] : ["Choose a valid drop rate variant."];
    }

    public override Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
    {
        return Task.FromResult(new ModOperationResult(ModOperationCode.Blocked, "Choose a drop rate variant."));
    }

    public Task<ModOperationResult> InstallAsync(ModOperationContext context, DropRatesOptions options, CancellationToken ct)
    {
        return Validate(options) is [var error]
                ? Task.FromResult(new ModOperationResult(ModOperationCode.Blocked, error))
                : DeployAsync(context, () => Load(root, options.Variant), ct);
    }

    private static PayloadFile[] Load(string root, DropRateVariant variant)
    {
        return FileDeployment.Load(root, Path.Combine("Drop Rates Enhanced", variant == DropRateVariant.NotSoBalanced
                ? "Not so Balanced" : variant.ToString()), "");
    }
}
