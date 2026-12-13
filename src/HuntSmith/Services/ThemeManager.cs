using Microsoft.Win32;
using System.Windows;

namespace HuntSmith.Services;

public sealed class ThemeManager
{
    private readonly ThemeSettingsStore store;
    private ResourceDictionary? current;

    public ThemeManager(ThemeSettingsStore store)
    {
        this.store = store;
        Choice = store.Load();
        SystemEvents.UserPreferenceChanged += (_, _) =>
        {
            if (Choice == ThemeChoice.System)
            {
                _ = (Application.Current?.Dispatcher.BeginInvoke(Apply));
            }
        };
    }

    public ThemeChoice Choice { get; private set; }

    public void Set(ThemeChoice choice)
    {
        Choice = choice;
        store.Save(choice);
        Apply();
    }

    public void Apply()
    {
        Application app = Application.Current;
        bool dark = Choice == ThemeChoice.Dark || (Choice == ThemeChoice.System && SystemUsesDarkTheme());
        app.ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light;
        ResourceDictionary next = new()
        {
            Source = new Uri($"pack://application:,,,/Themes/{(dark ? "Dark" : "Light")}.xaml")
        };
        if (current is not null)
        {
            _ = app.Resources.MergedDictionaries.Remove(current);
        }

        app.Resources.MergedDictionaries.Add(next);
        current = next;
    }

    private static bool SystemUsesDarkTheme()
    {
        return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is int light && light == 0;
    }
}
