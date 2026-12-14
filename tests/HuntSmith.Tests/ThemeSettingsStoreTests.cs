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
}
