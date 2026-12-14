using CommunityToolkit.Mvvm.ComponentModel;

namespace HuntSmith.ViewModels;

public partial class SplashViewModel : ObservableObject
{
    [ObservableProperty] private string message = "Loading HuntSmith...";
}
