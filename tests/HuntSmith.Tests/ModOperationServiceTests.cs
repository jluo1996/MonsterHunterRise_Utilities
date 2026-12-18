using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HuntSmith.Tests;

public class ModOperationServiceTests
{
    private static readonly ModItemModel Rise = new("rise", "shared", "Rise mod", "");
    private static readonly ModItemModel Other = new("other", "shared", "Other mod", "");
    private static ModOperationContext Target(ModItemModel mod)
    {
        return new(new(mod.GameId, "local", "root"), mod);
    }

    [Fact]
    public async Task RoutesByCompositeKey()
    {
        Handler rise = new();
        Handler other = new();
        ModOperationService service = Create(rise, other);
        Assert.Equal(ModInstallationStatus.Partial, await service.CheckInstallationStatusAsync(Target(Rise), default));
        Assert.Equal(ModOperationCode.Succeeded, (await service.InstallAsync(Target(Other), default)).Code);
        Assert.Equal(ModOperationCode.Succeeded, (await service.UninstallAsync(Target(Rise), default)).Code);
        Assert.Equal(0, rise.Installs);
        Assert.Equal(1, other.Installs);
        Assert.Equal(1, rise.Uninstalls);
        Assert.Equal(0, other.Uninstalls);
    }

    [Fact]
    public async Task InstallRequiresEveryDeclaredPrerequisite()
    {
        ModItemModel first = new("other", "first", "First library", "");
        ModItemModel second = new("other", "second", "Second library", "");
        ModItemModel mod = Other with { PrerequisiteIds = [first.Id, second.Id] };
        Handler installed = new() { Status = ModInstallationStatus.Installed };
        Handler partial = new();
        Handler target = new();
        ModOperationService service = new(new([new("other", "Other")], [mod, first, second]),
            new Dictionary<(string, string), IModHandler>
            {
                [("other", first.Id)] = installed,
                [("other", second.Id)] = partial,
                [("other", mod.Id)] = target
            }, NullLogger<ModOperationService>.Instance, new Guard(null));

        ModOperationResult blocked = await service.InstallAsync(Target(Other), default);
        Assert.Equal(ModOperationCode.Blocked, blocked.Code);
        Assert.Contains(second.Name, blocked.Message);
        Assert.DoesNotContain(first.Name, blocked.Message);
        Assert.Equal(0, target.Installs);

        partial.Status = ModInstallationStatus.Installed;
        Assert.Equal(ModOperationCode.Succeeded, (await service.InstallAsync(Target(Other), default)).Code);
        Assert.Equal(1, target.Installs);

        installed.Status = ModInstallationStatus.UpdateAvailable;
        partial.Status = ModInstallationStatus.NewerVersion;
        Assert.Equal(ModOperationCode.Succeeded, (await service.InstallAsync(Target(Other), default)).Code);
        Assert.Equal(2, target.Installs);
    }

    [Fact]
    public async Task RejectsMismatchedTarget()
    {
        Handler handler = new();
        ModOperationService service = Create(handler, handler);
        ModOperationContext target = Target(Rise) with { Mod = Other };
        Assert.Equal(ModInstallationStatus.Unknown, await service.CheckInstallationStatusAsync(target, default));
        Assert.Equal(ModOperationCode.Blocked, (await service.InstallAsync(target, default)).Code);
        Assert.Equal(0, handler.Checks + handler.Installs);
    }

    [Fact]
    public async Task OverlappingWriteReturnsBusyAndCancellationReleasesGate()
    {
        TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Handler handler = new()
        {
            Write = async ct =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
            return new(ModOperationCode.Succeeded, null);
        }
        };
        using CancellationTokenSource cts = new();
        ModOperationService service = Create(handler, handler);
        Task<ModOperationResult> pending = service.InstallAsync(Target(Rise), cts.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        try
        {
            Assert.Equal(ModOperationCode.Busy, (await service.UninstallAsync(Target(Other), default)
                .WaitAsync(TimeSpan.FromSeconds(5))).Code);
            Assert.Equal(0, handler.Uninstalls);
        }
        finally { cts.Cancel(); }
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(ModOperationCode.Succeeded, (await service.UninstallAsync(Target(Other), default)).Code);
    }

    [Fact]
    public async Task GuardDenialPreventsWrite()
    {
        Handler handler = new();
        ModOperationResult result = await Create(handler, handler, new Guard("Close the game.")).InstallAsync(Target(Rise), default);
        Assert.Equal(ModOperationCode.Blocked, result.Code);
        Assert.Equal("Close the game.", result.Message);
        Assert.Equal(0, handler.Installs);
    }

    [Theory]
    [InlineData(true, ModOperationCode.Succeeded, ModInstallationStatus.Unknown)]
    [InlineData(false, ModOperationCode.Failed, ModInstallationStatus.Partial)]
    public async Task RefreshPreservesWriteOutcome(bool checkThrows, ModOperationCode code, ModInstallationStatus status)
    {
        Handler handler = new() { CheckThrows = checkThrows, Write = _ => Task.FromResult(new ModOperationResult(code, null)) };
        ModOperationResult result = await Create(handler, handler).InstallAsync(Target(Rise), default);
        Assert.Equal(code, result.Code);
        Assert.Equal(status, result.Status);
        Assert.Equal(1, handler.Checks);
    }

    private sealed class Guard(string? reason) : IGameOperationGuard
    {
        public Task<string?> GetBlockReasonAsync(GameInstallation installation, CancellationToken ct)
        {
            return Task.FromResult(reason);
        }
    }

    private static ModOperationService Create(IModHandler rise, IModHandler other, IGameOperationGuard? guard = null)
    {
        return new(new([new("rise", "Rise"), new("other", "Other")], [Rise, Other]),
                new Dictionary<(string, string), IModHandler> { [("rise", "shared")] = rise, [("other", "shared")] = other },
                NullLogger<ModOperationService>.Instance, guard ?? new Guard(null));
    }

    private class Handler : IModHandler
    {
        public int Checks, Installs, Uninstalls;
        public bool CheckThrows { get; init; }
        public ModInstallationStatus Status { get; set; } = ModInstallationStatus.Partial;
        public Func<CancellationToken, Task<ModOperationResult>>? Write { get; init; }
        public Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context, CancellationToken ct)
        {
            Checks++;
            return CheckThrows ? throw new InvalidOperationException("Check failed.") : Task.FromResult(Status);
        }

        public Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
        {
            Installs++;
            return Write?.Invoke(ct) ?? Task.FromResult(new ModOperationResult(ModOperationCode.Succeeded, null));
        }

        public Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct)
        {
            Uninstalls++;
            return Task.FromResult(new ModOperationResult(ModOperationCode.Succeeded, null));
        }
    }
}
