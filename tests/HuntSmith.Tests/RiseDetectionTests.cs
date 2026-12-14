using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public sealed class RiseDetectionTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task AppliesOnlyConfirmedCurrentResult(bool accept, bool switchGame)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(root.FullName, "MonsterHunterRise.exe"), "");
            GameDefinition other = new("other", "Other");
            GameModCatalog catalog = new([new("rise", "Rise"), other], []);
            Dictionary<(string, string), IModHandler> handlers = [];
            GameInstallationResolver resolver = new(new Dictionary<string, string> { ["rise"] = "MonsterHunterRise.exe" });
            ModOperationService operations = new(catalog, handlers,
                NullLogger<HuntSmith.Core.Operations.ModOperationService>.Instance, resolver);
            PendingDetector detector = new();
            MainWindowViewModel model = new(catalog, handlers, operations, resolver,
                root.FullName, NullLogger<HuntSmith.ViewModels.MainWindowViewModel>.Instance, "",
                new Dictionary<string, IGameInstallationDetector> { ["rise"] = detector });
            Assert.Equal(0, detector.Calls);
            string original = model.Folder;
            bool prompted = false;
            Task pending = model.DetectFolderAsync((game, path) =>
            {
                Assert.Equal("rise", game.Id);
                Assert.Equal(root.FullName, path);
                prompted = true;
                return accept;
            }, message => throw new InvalidOperationException(message));
            if (switchGame)
            {
                model.SelectedGame = other;
            }

            detector.Result.SetResult(root.FullName);
            await pending;
            Assert.Equal(!switchGame, prompted);
            Assert.Equal(accept && !switchGame ? root.FullName : original, model.Folder);
        }
        finally { root.Delete(recursive: true); }
    }

    private sealed class PendingDetector : IGameInstallationDetector
    {
        public TaskCompletionSource<string?> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Calls { get; private set; }
        public Task<string?> FindFolderAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return Result.Task;
        }
    }

    [Theory]
    [InlineData("Rise", true, true)]
    [InlineData("Rise", false, false)]
    [InlineData(@"..\Rise", true, false)]
    public async Task ValidatesCandidatesInSecondarySteamLibrary(string folder, bool executable, bool found)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            DirectoryInfo primary = Directory.CreateDirectory(Path.Combine(root.FullName, "Steam", "steamapps"));
            DirectoryInfo secondary = Directory.CreateDirectory(Path.Combine(root.FullName, "Other Library", "steamapps"));
            DirectoryInfo game = Directory.CreateDirectory(Path.Combine(secondary.FullName, "common", "Rise"));
            if (executable)
            {
                File.WriteAllText(Path.Combine(game.FullName, "MonsterHunterRise.exe"), "");
            }

            string library = secondary.Parent!.FullName.Replace(@"\", @"\\");
            File.WriteAllText(Path.Combine(primary.FullName, "libraryfolders.vdf"),
                $"\"libraryfolders\" {{ \"1\" {{ \"path\" \"{library}\" }} }}");
            File.WriteAllText(Path.Combine(secondary.FullName, "appmanifest_1446780.acf"),
                $"\"AppState\" {{ \"installdir\" \"{folder.Replace(@"\", @"\\")}\" }}");
            GameInstallationResolver resolver = new(new Dictionary<string, string> { ["rise"] = "MonsterHunterRise.exe" });
            SteamInstallationDetector detector = new(() => primary.Parent!.FullName, resolver, "rise", "1446780",
                NullLogger<SteamInstallationDetector>.Instance);
            Assert.Equal(found ? game.FullName : null, await detector.FindFolderAsync(default));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task DetectsWorldInSteamLibraryUsingWorldManifestAndExecutable()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            DirectoryInfo steam = Directory.CreateDirectory(Path.Combine(root.FullName, "Steam"));
            DirectoryInfo apps = Directory.CreateDirectory(Path.Combine(steam.FullName, "steamapps"));
            DirectoryInfo game = Directory.CreateDirectory(Path.Combine(apps.FullName, "common", "Monster Hunter World"));
            File.WriteAllText(Path.Combine(game.FullName, "MonsterHunterWorld.exe"), "");
            File.WriteAllText(Path.Combine(apps.FullName, "appmanifest_582010.acf"),
                "\"AppState\" { \"installdir\" \"Monster Hunter World\" }");
            GameInstallationResolver resolver = new(new Dictionary<string, string>
            {
                ["world"] = "MonsterHunterWorld.exe"
            });
            SteamInstallationDetector detector = new(() => steam.FullName, resolver, "world", "582010",
                NullLogger<SteamInstallationDetector>.Instance);
            Assert.Equal(game.FullName, await detector.FindFolderAsync(default));
        }
        finally { root.Delete(recursive: true); }
    }
}
