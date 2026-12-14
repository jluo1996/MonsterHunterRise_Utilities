using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HuntSmith.Tests;

public class ConfigurableModTests
{
    [Fact]
    public async Task ConfiguredInstallRequiresValidExplicitOptions()
    {
        ModItemModel mod = new("rise", "sample", "Sample", "");
        ModOperationContext target = new(new("rise", "local", "root"), mod);
        ConfigurableHandler handler = new();
        ModOperationService service = new(new([new("rise", "Rise")], [mod]),
            new Dictionary<(string, string), IModHandler> { [("rise", "sample")] = handler },
            NullLogger<ModOperationService>.Instance, new AllowGuard());

        Assert.Equal(1, handler.CreateDefaults());
        Assert.Equal(ModOperationCode.Blocked, (await service.InstallAsync(target, default)).Code);
        Assert.Equal(ModOperationCode.Blocked, (await service.InstallAsync(target, "2", default)).Code);
        Assert.Equal(1, handler.PlainCalls);
        Assert.Equal("Must be positive.", (await service.InstallAsync(target, 0, default)).Message);
        Assert.Null(handler.Applied);

        ModOperationResult result = await service.InstallAsync(target, 2, default);
        Assert.Equal(ModOperationCode.Succeeded, result.Code);
        Assert.Equal(ModInstallationStatus.Installed, result.Status);
        Assert.Equal((target, 2), handler.Applied!.Value);
    }

    private sealed class AllowGuard : IGameOperationGuard
    {
        public Task<string?> GetBlockReasonAsync(GameInstallation installation, CancellationToken ct)
        {
            return Task.FromResult<string?>(null);
        }
    }

    private sealed class ConfigurableHandler : IModHandler, IConfigurableMod<int>
    {
        public (ModOperationContext, int)? Applied { get; private set; }
        public int PlainCalls { get; private set; }
        public int CreateDefaults()
        {
            return 1;
        }

        public IReadOnlyList<string> Validate(int options)
        {
            return options > 0 ? [] : ["Must be positive."];
        }

        public Task<ModOperationResult> InstallAsync(ModOperationContext context, int options, CancellationToken ct)
        {
            Applied = (context, options);
            return Task.FromResult(new ModOperationResult(ModOperationCode.Succeeded, null));
        }

        public Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context, CancellationToken ct)
        {
            return Task.FromResult(Applied.HasValue ? ModInstallationStatus.Installed : ModInstallationStatus.NotInstalled);
        }

        public Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
        {
            PlainCalls++;
            return Task.FromResult(new ModOperationResult(ModOperationCode.Blocked, "Options required."));
        }

        public Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct)
        {
            Applied = null;
            return Task.FromResult(new ModOperationResult(ModOperationCode.Succeeded, null));
        }
    }
}
