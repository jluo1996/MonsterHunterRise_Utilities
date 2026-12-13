using HuntSmith.ViewModels;
using System.Windows;

namespace HuntSmith.Views;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        DataContext = new SplashViewModel();
    }
}
