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
            BackupResult result = await new SteamUserdataBackupService(() => steam, () => running,
                "Monster Hunter Rise", "1446780").BackupAsync(output, default);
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

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task WorldBacksUpOnlyRemoteSaveDataWhenClosed(bool running, bool hasSave)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string steam = Path.Combine(root.FullName, "Steam");
            DirectoryInfo userdata = Directory.CreateDirectory(Path.Combine(steam, "userdata"));
            if (hasSave)
            {
                DirectoryInfo app = Directory.CreateDirectory(Path.Combine(userdata.FullName, "123", "582010"));
                DirectoryInfo remote = Directory.CreateDirectory(Path.Combine(app.FullName, "remote"));
                File.WriteAllText(Path.Combine(remote.FullName, "save.bin"), "world save");
                File.WriteAllText(Path.Combine(app.FullName, "not-save.bin"), "exclude");
            }

            string output = Path.Combine(root.FullName, "HuntSmith", "userdata", "world");
            BackupResult result = await new SteamUserdataBackupService(() => steam, () => running,
                "Monster Hunter: World", "582010", "remote").BackupAsync(output, default);
            Assert.Equal(hasSave && !running, result.Location is not null);
            if (result.Location is { } location)
            {
                Assert.Equal("world save", File.ReadAllText(Path.Combine(location, "123", "remote", "save.bin")));
                Assert.False(File.Exists(Path.Combine(location, "123", "remote", "not-save.bin")));
                Assert.False(File.Exists(Path.Combine(location, "123", "not-save.bin")));
            }
            else
            {
                Assert.False(Directory.Exists(output));
            }
        }
        finally { root.Delete(recursive: true); }
    }
}
