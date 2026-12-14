using HuntSmith.Services;
using Xunit;

public sealed class SaveBackupTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task RiseBacksUpOnlyWhenClosedAndSaveExists(bool running, bool hasSave)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string steam = Path.Combine(root.FullName, "Steam");
            DirectoryInfo userdata = Directory.CreateDirectory(Path.Combine(steam, "userdata"));
            if (hasSave)
            {
                DirectoryInfo remote = Directory.CreateDirectory(Path.Combine(userdata.FullName, "123", "1446780", "remote"));
                File.WriteAllText(Path.Combine(remote.FullName, "save.bin"), "save");
            }
            string output = Path.Combine(root.FullName, "Backups");
            BackupResult result = await new RiseSteamBackupService(() => steam, () => running).BackupAsync(output, default);
            Assert.Equal(hasSave && !running, result.Location is not null);
            if (result.Location is { } location)
            {
                Assert.Equal("save", File.ReadAllText(Path.Combine(location, "123", "remote", "save.bin")));
            }
            else
            {
                Assert.False(Directory.Exists(output));
            }
        }
        finally { root.Delete(recursive: true); }
    }
}
