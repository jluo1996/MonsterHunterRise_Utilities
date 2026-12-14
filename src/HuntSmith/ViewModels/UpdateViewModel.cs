using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HuntSmith.Core.Updates;
using HuntSmith.Services;
using System.Diagnostics;

namespace HuntSmith.ViewModels;

public partial class UpdateViewModel(
    IUpdateChecker checker,
    IUpdateDownloader downloader,
    IUpdateInstallerLauncher launcher,
    Func<UpdateSettings> load,
    Action<UpdateSettings> save,
    string installedVersion,
    Action requestShutdown) : ObservableObject
{
    private UpdateSettings settings = load();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBannerVisible))]
    private ReleaseInfo? available;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBannerVisible))]
    private bool dismissed;

    [ObservableProperty]
    private double progress;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? status;

    public bool IsBannerVisible => Available is not null && !Dismissed;

    public string Version => installedVersion;

    public bool IncludePrerelease
    {
        get => settings.IncludePrerelease;
        set
        {
            if (settings.IncludePrerelease != value)
            {
                settings = settings with { IncludePrerelease = value };
                save(settings);
                OnPropertyChanged();
            }
        }
    }

    public bool CheckOnStartup
    {
        get => settings.CheckOnStartup;
        set
        {
            if (settings.CheckOnStartup != value)
            {
                settings = settings with { CheckOnStartup = value };
                save(settings);
                OnPropertyChanged();
            }
        }
    }

    public async Task CheckOnStartupAsync(bool force = false)
    {
        if (!force && !CheckOnStartup)
        {
            return;
        }
        try
        {
            Available = await checker.CheckAsync(installedVersion, IncludePrerelease, CancellationToken.None);
            Dismissed = false;
        }
        catch (Exception)
        {
            // A failed background check is deliberately silent.
        }
    }

    [RelayCommand]
    private async Task CheckNowAsync()
    {
        Status = "Checking for updates…";
        try
        {
            Available = await checker.CheckAsync(installedVersion, IncludePrerelease, CancellationToken.None);
            Dismissed = false;
            Status = Available is null ? "You're up to date." : $"{Available.Tag} is available.";
        }
        catch (Exception ex)
        {
            Status = $"Could not check for updates: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (Available is not { } release || IsBusy)
        {
            return;
        }
        IsBusy = true;
        Progress = 0;
        Status = "Downloading update…";
        try
        {
            string path = await downloader.DownloadAsync(release, new Progress<double>(p => Progress = p), CancellationToken.None);
            if (launcher.Launch(path))
            {
                requestShutdown();
            }
            else
            {
                Status = "Update cancelled.";
            }
        }
        catch (Exception ex)
        {
            Status = $"Update failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Dismiss()
    {
        Dismissed = true;
    }

    [RelayCommand]
    private void OpenReleaseNotes()
    {
        if (Available is { HtmlUrl.Length: > 0 } release)
        {
            try { _ = Process.Start(new ProcessStartInfo(release.HtmlUrl) { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
        }
    }
}
