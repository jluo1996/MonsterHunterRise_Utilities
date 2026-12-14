using HuntSmith.Core.Updates;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using Xunit;

namespace HuntSmith.Tests;

public class UpdateViewModelTests
{
    private sealed class FakeChecker(ReleaseInfo? result, Exception? error = null) : IUpdateChecker
    {
        public int Calls { get; private set; }
        public bool? LastIncludePrerelease { get; private set; }

        public Task<ReleaseInfo?> CheckAsync(string installedVersion, bool includePrerelease, CancellationToken ct)
        {
            Calls++;
            LastIncludePrerelease = includePrerelease;
            return error is null ? Task.FromResult(result) : Task.FromException<ReleaseInfo?>(error);
        }
    }

    private sealed class FakeDownloader(Exception? error = null) : IUpdateDownloader
    {
        public Task<string> DownloadAsync(ReleaseInfo release, IProgress<double> progress, CancellationToken ct)
        {
            return error is null ? Task.FromResult("C:\\temp\\x.msi") : Task.FromException<string>(error);
        }
    }

    private sealed class FakeLauncher(bool accepted) : IUpdateInstallerLauncher
    {
        public int Launches { get; private set; }

        public bool Launch(string msiPath)
        {
            Launches++;
            return accepted;
        }
    }

    private static readonly ReleaseInfo Release =
        new("v3.0.12-nightly", "n", true, false, "https://x/n", "", DateTimeOffset.UnixEpoch, "https://x/n.msi", null, 0);

    private sealed class Harness
    {
        public FakeChecker Checker = null!;
        public FakeLauncher Launcher = null!;
        public UpdateSettings Settings = new(false, true);
        public int Shutdowns;
        public UpdateViewModel Vm = null!;
    }

    private static Harness Make(ReleaseInfo? found = null, Exception? checkError = null, Exception? downloadError = null,
        bool launchAccepted = true, UpdateSettings? settings = null)
    {
        Harness h = new()
        {
            Settings = settings ?? new UpdateSettings(false, true),
            Checker = new FakeChecker(found, checkError),
            Launcher = new FakeLauncher(launchAccepted)
        };
        h.Vm = new UpdateViewModel(h.Checker, new FakeDownloader(downloadError), h.Launcher,
            () => h.Settings, s => h.Settings = s, "3.0.10.1", () => h.Shutdowns++);
        return h;
    }

    [Fact]
    public async Task StartupCheckShowsBannerWhenUpdateFound()
    {
        Harness h = Make(Release);
        await h.Vm.CheckOnStartupAsync();
        Assert.True(h.Vm.IsBannerVisible);
        Assert.Equal("v3.0.12-nightly", h.Vm.Available?.Tag);
    }

    [Fact]
    public async Task StartupCheckSwallowsErrorsSilently()
    {
        Harness h = Make(checkError: new HttpRequestException("offline"));
        await h.Vm.CheckOnStartupAsync();
        Assert.False(h.Vm.IsBannerVisible);
        Assert.Null(h.Vm.Status);
    }

    [Fact]
    public async Task StartupCheckSkippedWhenDisabled()
    {
        Harness h = Make(Release, settings: new UpdateSettings(false, false));
        await h.Vm.CheckOnStartupAsync();
        Assert.Equal(0, h.Checker.Calls);
    }

    [Fact]
    public async Task ManualCheckReportsErrors()
    {
        Harness h = Make(checkError: new HttpRequestException("offline"));
        await h.Vm.CheckNowCommand.ExecuteAsync(null);
        Assert.False(string.IsNullOrWhiteSpace(h.Vm.Status));
        Assert.False(h.Vm.IsBannerVisible);
    }

    [Fact]
    public async Task ManualCheckReportsUpToDate()
    {
        Harness h = Make(found: null);
        await h.Vm.CheckNowCommand.ExecuteAsync(null);
        Assert.Contains("up to date", h.Vm.Status, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UpdateLaunchesInstallerThenShutsDown()
    {
        Harness h = Make(Release);
        await h.Vm.CheckOnStartupAsync();
        await h.Vm.UpdateCommand.ExecuteAsync(null);
        Assert.Equal(1, h.Launcher.Launches);
        Assert.Equal(1, h.Shutdowns);
    }

    [Fact]
    public async Task CancelledElevationKeepsAppRunning()
    {
        Harness h = Make(Release, launchAccepted: false);
        await h.Vm.CheckOnStartupAsync();
        await h.Vm.UpdateCommand.ExecuteAsync(null);
        Assert.Equal(0, h.Shutdowns);
        Assert.Contains("cancel", h.Vm.Status, StringComparison.OrdinalIgnoreCase);
        Assert.True(h.Vm.IsBannerVisible);
        Assert.False(h.Vm.IsBusy);
    }

    [Fact]
    public async Task ChecksumFailureDoesNotLaunch()
    {
        Harness h = Make(Release, downloadError: new InvalidDataException("bad hash"));
        await h.Vm.CheckOnStartupAsync();
        await h.Vm.UpdateCommand.ExecuteAsync(null);
        Assert.Equal(0, h.Launcher.Launches);
        Assert.Equal(0, h.Shutdowns);
        Assert.False(string.IsNullOrWhiteSpace(h.Vm.Status));
        Assert.False(h.Vm.IsBusy);
    }

    [Fact]
    public async Task TogglingPrereleasePersistsAndIsUsedByCheck()
    {
        Harness h = Make();
        h.Vm.IncludePrerelease = true;
        Assert.True(h.Settings.IncludePrerelease);
        await h.Vm.CheckNowCommand.ExecuteAsync(null);
        Assert.True(h.Checker.LastIncludePrerelease);
    }

    [Fact]
    public async Task DismissHidesBanner()
    {
        Harness h = Make(Release);
        await h.Vm.CheckOnStartupAsync();
        h.Vm.DismissCommand.Execute(null);
        Assert.False(h.Vm.IsBannerVisible);
    }
}
