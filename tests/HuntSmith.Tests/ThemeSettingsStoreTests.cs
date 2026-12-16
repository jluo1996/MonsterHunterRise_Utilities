using HuntSmith.Services;
using Xunit;

namespace HuntSmith.Tests;

public class ThemeSettingsStoreTests
{
    private static string TempPath()
    {
        return Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json");
    }

    [Fact]
    public void RoundTripsChoice()
    {
        ThemeSettingsStore store = new(TempPath());
        store.Save(ThemeChoice.Dark);
        Assert.Equal(ThemeChoice.Dark, store.Load());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    [InlineData("{\"Theme\":42}")]
    public void FallsBackToSystem(string? content)
    {
        string path = TempPath();
        if (content is not null)
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }
        Assert.Equal(ThemeChoice.System, new ThemeSettingsStore(path).Load());
    }

    [Fact]
    public void UpdateSettingsDefaultWhenMissingOrCorrupt()
    {
        Assert.Equal(new UpdateSettings(false, true), new ThemeSettingsStore(TempPath()).LoadUpdates());
        string path = TempPath();
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "not json");
        Assert.Equal(new UpdateSettings(false, true), new ThemeSettingsStore(path).LoadUpdates());
    }

    [Fact]
    public void LegacyThemeOnlyFileKeepsUpdateDefaults()
    {
        string path = TempPath();
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{\"Theme\":2}");
        ThemeSettingsStore store = new(path);
        Assert.Equal(ThemeChoice.Dark, store.Load());
        Assert.Equal(new UpdateSettings(false, true), store.LoadUpdates());
    }

    [Fact]
    public void UpdateSettingsRoundTripAndDoNotEraseTheme()
    {
        ThemeSettingsStore store = new(TempPath());
        store.Save(ThemeChoice.Dark);
        store.SaveUpdates(new UpdateSettings(true, false));
        Assert.Equal(new UpdateSettings(true, false), store.LoadUpdates());
        Assert.Equal(ThemeChoice.Dark, store.Load());
        store.Save(ThemeChoice.Light);
        Assert.Equal(new UpdateSettings(true, false), store.LoadUpdates());
    }

    [Fact]
    public void SelectedGameRoundTripAndDoesNotEraseOtherSettings()
    {
        ThemeSettingsStore store = new(TempPath());
        store.Save(ThemeChoice.Dark);
        store.SaveUpdates(new UpdateSettings(true, false));
        store.SaveSelectedGame("world");

        Assert.Equal("world", store.LoadSelectedGame());
        Assert.Equal(ThemeChoice.Dark, store.Load());
        Assert.Equal(new UpdateSettings(true, false), store.LoadUpdates());
    }
}
