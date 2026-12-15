using System.IO;
using System.Text.Json;

namespace HuntSmith.Services;

public enum ThemeChoice { System, Light, Dark }

public sealed record UpdateSettings(bool IncludePrerelease, bool CheckOnStartup);

public sealed class ThemeSettingsStore(string path)
{
    private sealed class Settings
    {
        public ThemeChoice Theme { get; set; }
        public bool IncludePrerelease { get; set; }
        public bool CheckOnStartup { get; set; } = true;
        public string? SelectedGameId { get; set; }
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuntSmith", "settings.json");

    public ThemeChoice Load()
    {
        Settings? settings = Read();
        return settings is not null && Enum.IsDefined(settings.Theme) ? settings.Theme : ThemeChoice.System;
    }

    public void Save(ThemeChoice choice)
    {
        Settings settings = Read() ?? new Settings();
        settings.Theme = choice;
        Write(settings);
    }

    public UpdateSettings LoadUpdates()
    {
        Settings? settings = Read();
        return settings is null ? new UpdateSettings(false, true) : new UpdateSettings(settings.IncludePrerelease, settings.CheckOnStartup);
    }

    public void SaveUpdates(UpdateSettings updates)
    {
        Settings settings = Read() ?? new Settings();
        settings.IncludePrerelease = updates.IncludePrerelease;
        settings.CheckOnStartup = updates.CheckOnStartup;
        Write(settings);
    }

    public string? LoadSelectedGame()
    {
        return Read()?.SelectedGameId;
    }

    public void SaveSelectedGame(string? gameId)
    {
        Settings settings = Read() ?? new Settings();
        settings.SelectedGameId = gameId;
        Write(settings);
    }

    private Settings? Read()
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private void Write(Settings settings)
    {
        try
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(settings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Preferences are best-effort; they still apply for this session.
        }
    }
}
