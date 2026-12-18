using HuntSmith.Core.Mods.Rise;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace HuntSmith
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            UpdateBanner.DataContext = ((App)Application.Current).Updates;
            SettingsMenu.DataContext = UpdateBanner.DataContext;
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(LogButtonClick), true);
            AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(LogMenuClick), true);
        }

        private void ViewOpened(object sender, RoutedEventArgs e)
        {
            ThemeChoice choice = ((App)Application.Current).Theme.Choice;
            ThemeSystem.IsChecked = choice == Services.ThemeChoice.System;
            ThemeLight.IsChecked = choice == Services.ThemeChoice.Light;
            ThemeDark.IsChecked = choice == Services.ThemeChoice.Dark;
        }

        private void ThemeClick(object sender, RoutedEventArgs e)
        {
            ThemeChoice choice = Enum.Parse<Services.ThemeChoice>((string)((MenuItem)sender).Tag);
            ((App)Application.Current).Theme.Set(choice);
            ViewOpened(sender, e);
        }

        private ViewModels.MainWindowViewModel Model => (ViewModels.MainWindowViewModel)DataContext;

        private async void BackupSaveData(object sender, RoutedEventArgs e)
        {
            if (!Model.CanBackup || Model.SelectedGame is not { } game)
            {
                return;
            }

            if (MessageBox.Show(this, $"Back up save data for {game.DisplayName}?", "Confirm backup",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            {
                await Model.BackupCommand.ExecuteAsync(null);
            }
        }

        private async void DetectGameFolder(object sender, RoutedEventArgs e)
        {
            await Model.DetectFolderAsync(
                (game, path) => IsLoaded && MessageBox.Show(this,
                    $"Detected {game.DisplayName} at:\n\n{path}\n\nUse this as the selected game folder?",
                    "Auto Detect Game Folder", MessageBoxButton.YesNo, MessageBoxImage.Question,
                    MessageBoxResult.No) == MessageBoxResult.Yes,
                message =>
                {
                    if (IsLoaded)
                    {
                        _ = MessageBox.Show(this, message, "Auto Detect Game Folder", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                });
        }

        private void LogButtonClick(object sender, RoutedEventArgs e)
        {
            switch (e.OriginalSource)
            {
                case CheckBox { DataContext: ModItemViewModel row } checkBox:
                    Model.LogInteraction(checkBox.IsChecked == true ? "Checked mod" : "Unchecked mod", row.Model.Id);
                    break;
                case Button { Content: string label } button:
                    Model.LogInteraction(label, (button.DataContext as ModItemViewModel)?.Model.Id);
                    break;
            }
        }

        private void LogMenuClick(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is MenuItem { Header: string label })
            {
                Model.LogInteraction(label.Replace("_", ""));
            }
        }

        private void HelpOpened(object sender, RoutedEventArgs e)
        {
            Model.LogInteraction("Opened Help menu");
        }

        private void GameListOpened(object? sender, EventArgs e)
        {
            Model.LogInteraction("Opened game selector");
        }

        private void GameSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && e.AddedItems.Count > 0 && e.AddedItems[0] is Core.Catalog.GameDefinition game)
            {
                Model.LogInteraction("Selected game", game.Id);
            }
        }

        private void ModRowChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ReferenceEquals(sender, e.OriginalSource) && e.AddedItems.Count > 0
                && e.AddedItems[0] is ModItemViewModel row)
            {
                Model.LogInteraction("Selected mod row", row.Model.Id);
            }
        }

        private async void CheckForUpdates(object sender, RoutedEventArgs e)
        {
            UpdateViewModel updates = ((App)Application.Current).Updates;
            if (!updates.CheckNowCommand.CanExecute(null))
            {
                return;
            }

            await updates.CheckNowCommand.ExecuteAsync(null);
            if (!updates.IsBannerVisible && updates.Status is { } status && IsLoaded)
            {
                _ = MessageBox.Show(this, status, "Check for updates", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void About(object sender, RoutedEventArgs e)
        {
            _ = new Views.AboutWindow { Owner = this }.ShowDialog();
        }

        private async void Browse(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog dialog = new() { Title = "Select the game installation folder" };
            bool accepted = dialog.ShowDialog(this) == true;
            Model.LogInteraction(accepted ? "Accepted game folder" : "Cancelled game folder selection");
            if (accepted)
            {
                await Model.SetFolderAsync(dialog.FolderName);
            }
        }

        private async void Uninstall(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageBox.Show(this, "Uninstall the selected mods?", "Confirm uninstall",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
            Model.LogInteraction(confirmed ? "Confirmed uninstall" : "Declined uninstall");
            if (confirmed)
            {
                await Model.RunAsync(false);
            }
        }

        private void Configure(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: ModItemViewModel row })
            {
                return;
            }

            try
            {
                ComboBox choices = new() { Margin = new Thickness(0, 0, 0, 12) };
                switch (row.Options)
                {
                    case TeleportOptions teleport:
                        choices.ItemsSource = File.ReadLines(Model.GestureFile)
                            .Where(line => !string.IsNullOrWhiteSpace(line))
                            .Select(line => line.Split(',')[0].Trim()).Order().ToArray();
                        choices.SelectedItem = teleport.GestureName;
                        break;
                    case DropRatesOptions dropRates:
                        choices.ItemsSource = Enum.GetValues<DropRateVariant>();
                        choices.SelectedItem = dropRates.Variant;
                        break;
                    default: return;
                }

                Button save = new() { Content = "Save", IsDefault = true, MinWidth = 80 };
                Button cancel = new() { Content = "Cancel", IsCancel = true, MinWidth = 80, Margin = new Thickness(8, 0, 0, 0) };
                StackPanel actions = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                _ = actions.Children.Add(save);
                _ = actions.Children.Add(cancel);
                StackPanel panel = new() { Margin = new Thickness(16) };
                _ = panel.Children.Add(choices);
                _ = panel.Children.Add(actions);
                Window dialog = new()
                {
                    Owner = this,
                    Title = $"Configure {row.Model.Name}",
                    Content = panel,
                    Width = 380,
                    SizeToContent = SizeToContent.Height,
                    ResizeMode = ResizeMode.NoResize,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    ShowInTaskbar = false
                };
                choices.DropDownOpened += (_, _) => Model.LogInteraction("Opened configuration options", row.Model.Id);
                choices.SelectionChanged += (_, _) =>
                    Model.LogInteraction("Changed configuration option", row.Model.Id);
                cancel.Click += (_, _) => Model.LogInteraction("Cancelled configuration", row.Model.Id);
                dialog.Closing += (_, _) => Model.LogInteraction("Closed configuration dialog", row.Model.Id);
                save.Click += (_, _) =>
                {
                    Model.LogInteraction("Clicked Save configuration", row.Model.Id);
                    try
                    {
                        IReadOnlyList<string> errors = choices.SelectedItem is { } choice ? row.SaveOption(choice) : ["Choose an option."];
                        if (errors.Count == 0)
                        {
                            dialog.DialogResult = true;
                        }
                        else
                        {
                            _ = MessageBox.Show(dialog, string.Join(Environment.NewLine, errors), "Invalid configuration");
                        }
                    }
                    catch (IOException ex) { _ = MessageBox.Show(dialog, ex.Message, "Configuration unavailable"); }
                    catch (UnauthorizedAccessException ex) { _ = MessageBox.Show(dialog, ex.Message, "Configuration unavailable"); }
                };
                _ = dialog.ShowDialog();
            }
            catch (IOException ex) { _ = MessageBox.Show(this, ex.Message, "Configuration unavailable"); }
            catch (UnauthorizedAccessException ex) { _ = MessageBox.Show(this, ex.Message, "Configuration unavailable"); }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            Model.LogInteraction("Requested main window close");
            if (Model.Busy)
            {
                e.Cancel = true;
            }

            base.OnClosing(e);
        }
    }
}