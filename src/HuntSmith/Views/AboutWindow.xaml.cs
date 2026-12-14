using HuntSmith.ViewModels;
using System.Windows;

namespace HuntSmith.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        DataContext = new AboutViewModel(((App)Application.Current).Updates);
    }
}
