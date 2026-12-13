using System.IO;
using System.Text.Json;

namespace HuntSmith.Services;

public enum ThemeChoice { System, Light, Dark }

public sealed class ThemeSettingsStore(string path)
{
    private sealed record Settings(ThemeChoice Theme);

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuntSmith", "settings.json");

    public ThemeChoice Load()
    {
        try
        {
            Settings? settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path));
            return settings is not null && Enum.IsDefined(settings.Theme) ? settings.Theme : ThemeChoice.System;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return ThemeChoice.System;
        }
    }

    public void Save(ThemeChoice choice)
    {
        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(new Settings(choice)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Preference is best-effort; the theme still applies for this session.
        }
    }
}
