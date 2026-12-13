using HuntSmith.Services;
using Xunit;

public class GameInstallationResolverTests
{
    [Fact]
    public void RequiresRegisteredExecutableAndRechecksRemovedExecutable()
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory();
        GameInstallationResolver resolver = new(new Dictionary<string, string> { ["rise"] = "test.exe" });
        string exe = Path.Combine(folder.FullName, "test.exe");
        try
        {
            Assert.Null(resolver.Resolve("rise", folder.FullName));
            File.WriteAllText(exe, "");
            Assert.NotNull(resolver.Resolve("rise", folder.FullName));
            Assert.Null(resolver.Resolve("other", folder.FullName));
            File.Delete(exe);
            Assert.Null(resolver.Resolve("rise", folder.FullName));
        }
        finally { Directory.Delete(folder.FullName, recursive: true); }
    }
}
