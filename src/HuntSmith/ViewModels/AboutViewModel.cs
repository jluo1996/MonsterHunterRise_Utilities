using CommunityToolkit.Mvvm.Input;
using HuntSmith.Services;
using System.Diagnostics;

namespace HuntSmith.ViewModels;

public partial class AboutViewModel(UpdateViewModel? updates = null)
{
    public const string RepositoryUrl = "https://github.com/jluo1996/HuntSmith";

    public UpdateViewModel? Updates { get; } = updates;

    public string Version { get; } = $"Version: {AppVersionProvider.GetVersion()}";
    public string Repository => RepositoryUrl;

    [RelayCommand]
    private void OpenRepository()
    {
        try { _ = Process.Start(new ProcessStartInfo(RepositoryUrl) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }
}
