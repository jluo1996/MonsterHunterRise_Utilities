using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class MainWindowViewModelTests
{
    [Fact]
    public void SwitchingGamesReplacesRowsAndClearsSelection()
    {
        GameDefinition rise = new("rise", "Rise");
        GameDefinition other = new("other", "Other");
        GameModCatalog catalog = new([rise, other],
            [new("rise", "one", "One", ""), new("other", "two", "Two", "")]);
        Dictionary<(string, string), IModHandler> handlers = [];
        GameInstallationResolver resolver = new(new Dictionary<string, string>());
        ModOperationService operations = new(catalog, handlers, NullLogger<ModOperationService>.Instance, resolver);
        MainWindowViewModel model = new(catalog, handlers, operations, resolver, AppContext.BaseDirectory,
            NullLogger<MainWindowViewModel>.Instance, "");
        Assert.Equal("one", Assert.Single(model.Mods).Model.Id);
        model.Mods[0].Selected = true;
        model.SelectedGame = other;
        ModItemViewModel row = Assert.Single(model.Mods);
        Assert.Equal("two", row.Model.Id);
        Assert.False(row.Selected);
        Assert.False(model.CanWrite);
    }

    [Fact]
    public void RestoresAndPersistsSelectedGame()
    {
        GameDefinition rise = new("rise", "Rise");
        GameDefinition world = new("world", "World");
        GameModCatalog catalog = new([rise, world], []);
        Dictionary<(string, string), IModHandler> handlers = [];
        GameInstallationResolver resolver = new(new Dictionary<string, string>());
        ModOperationService operations = new(catalog, handlers, NullLogger<ModOperationService>.Instance, resolver);
        ThemeSettingsStore settings = new(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "settings.json"));
        settings.SaveSelectedGame("world");

        MainWindowViewModel model = new(catalog, handlers, operations, resolver, AppContext.BaseDirectory,
            NullLogger<MainWindowViewModel>.Instance, "", settings: settings);

        Assert.Same(world, model.SelectedGame);
        model.SelectedGame = rise;
        Assert.Equal("rise", settings.LoadSelectedGame());
    }

    [Fact]
    public async Task GameWithoutModsShowsEmptyStateAndDisablesWrites()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(root.FullName, "MonsterHunterWorld.exe"), "");
            GameDefinition world = new("world", "Monster Hunter: World");
            GameModCatalog catalog = new([world], []);
            Dictionary<(string, string), IModHandler> handlers = [];
            GameInstallationResolver resolver = new(new Dictionary<string, string>
            {
                ["world"] = "MonsterHunterWorld.exe"
            });
            ModOperationService operations = new(catalog, handlers, NullLogger<ModOperationService>.Instance, resolver);
            MainWindowViewModel model = new(catalog, handlers, operations, resolver, root.FullName,
                NullLogger<MainWindowViewModel>.Instance, "");
            await model.SetFolderAsync(root.FullName);
            Assert.Empty(model.Mods);
            Assert.Equal("No mods are available for Monster Hunter: World yet.", model.Feedback);
            Assert.False(model.CanWrite);
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task BackupUsesUserdataDirectoryUnderHuntSmithRoot()
    {
        GameDefinition world = new("world", "Monster Hunter: World");
        GameModCatalog catalog = new([world], []);
        Dictionary<(string, string), IModHandler> handlers = [];
        GameInstallationResolver resolver = new(new Dictionary<string, string>());
        ModOperationService operations = new(catalog, handlers, NullLogger<ModOperationService>.Instance, resolver);
        RecordingBackupService backup = new();
        MainWindowViewModel model = new(catalog, handlers, operations, resolver, AppContext.BaseDirectory,
            NullLogger<MainWindowViewModel>.Instance, "",
            backups: new Dictionary<string, IGameBackupService> { ["world"] = backup });
        await model.BackupCommand.ExecuteAsync(null);
        Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HuntSmith", "userdata", "world"), backup.BackupRoot);
    }

    private sealed class RecordingBackupService : IGameBackupService
    {
        public string? BackupRoot { get; private set; }

        public Task<BackupResult> BackupAsync(string backupRoot, CancellationToken cancellationToken)
        {
            BackupRoot = backupRoot;
            return Task.FromResult(new BackupResult("No save data."));
        }
    }
}
