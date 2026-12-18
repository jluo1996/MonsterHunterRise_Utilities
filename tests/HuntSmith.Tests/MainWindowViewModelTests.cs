using HuntSmith.Core.Catalog;
using HuntSmith.Core.Operations;
using HuntSmith.Services;
using HuntSmith.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class MainWindowViewModelTests
{
    [Fact]
    public void ModDetailsAndRequirementsExpandOneRowAtATime()
    {
        GameDefinition rise = new("rise", "Rise");
        ModItemModel framework = new("rise", "framework", "Framework", "");
        ModItemModel first = new("rise", "first", "First", "Short summary.")
        {
            Details = "Longer explanation.",
            PrerequisiteIds = ["framework"]
        };
        ModItemModel second = new("rise", "second", "Second", "") { Version = "2.0" };
        GameModCatalog catalog = new([rise], [framework, first, second]);
        Dictionary<(string, string), IModHandler> handlers = [];
        GameInstallationResolver resolver = new(new Dictionary<string, string>());
        ModOperationService operations = new(catalog, handlers, NullLogger<ModOperationService>.Instance, resolver);
        MainWindowViewModel model = new(catalog, handlers, operations, resolver, AppContext.BaseDirectory,
            NullLogger<MainWindowViewModel>.Instance, "");

        ModItemViewModel firstRow = Assert.Single(model.Mods, row => row.Model.Id == "first");
        ModItemViewModel secondRow = Assert.Single(model.Mods, row => row.Model.Id == "second");
        Assert.Equal(["Framework"], firstRow.Requirements);
        Assert.Equal("Longer explanation.", firstRow.Model.Details);
        Assert.True(firstRow.HasAdditionalInfo);
        Assert.True(secondRow.HasAdditionalInfo);
        Assert.Equal("Current Version 2.0", secondRow.VersionText);

        firstRow.IsDetailsExpanded = true;
        firstRow.Selected = true;
        secondRow.IsDetailsExpanded = true;

        Assert.False(firstRow.IsDetailsExpanded);
        Assert.True(secondRow.IsDetailsExpanded);
        Assert.True(firstRow.Selected);
    }

    [Fact]
    public async Task ModDetailsShowInstalledVersionWhenAnUpdateIsAvailable()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "MonsterHunterRise.exe"), "");
            GameDefinition rise = new("rise", "Rise");
            ModItemModel mod = new("rise", "mod", "Mod", "") { Version = "2.0" };
            GameModCatalog catalog = new([rise], [mod]);
            Dictionary<(string, string), IModHandler> handlers = new()
            {
                [("rise", "mod")] = new UpdateAvailableHandler("1.0")
            };
            GameInstallationResolver resolver = new(new Dictionary<string, string>
            {
                ["rise"] = "MonsterHunterRise.exe"
            });
            ModOperationService operations = new(catalog, handlers,
                NullLogger<ModOperationService>.Instance, resolver);
            MainWindowViewModel model = new(catalog, handlers, operations, resolver, root.FullName,
                NullLogger<MainWindowViewModel>.Instance, "");

            await model.SetFolderAsync(root.FullName);

            ModItemViewModel row = Assert.Single(model.Mods);
            Assert.Equal(ModInstallationStatus.UpdateAvailable, row.Status);
            Assert.Equal("Current Version 1.0", row.VersionText);
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public void ModDetailsDefaultToEmpty()
    {
        ModItemModel mod = new("rise", "mod", "Mod", "Summary.");

        Assert.Equal("", mod.Details);
    }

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

    private sealed class UpdateAvailableHandler(string installedVersion) : IModHandler
    {
        public string? GetInstalledVersion(ModOperationContext context)
        {
            return installedVersion;
        }

        public Task<ModInstallationStatus> CheckInstallationStatusAsync(ModOperationContext context,
            CancellationToken ct)
        {
            return Task.FromResult(ModInstallationStatus.UpdateAvailable);
        }

        public Task<ModOperationResult> InstallAsync(ModOperationContext context, CancellationToken ct)
        {
            return Task.FromResult(new ModOperationResult(ModOperationCode.Succeeded, null));
        }

        public Task<ModOperationResult> UninstallAsync(ModOperationContext context, CancellationToken ct)
        {
            return Task.FromResult(new ModOperationResult(ModOperationCode.Succeeded, null));
        }
    }
}
