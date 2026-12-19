using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Mods.Rise;
using HuntSmith.Core.Operations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace HuntSmith.Tests;

public sealed class RiseTests
{
    private static string ResourceRoot()
    {
        DirectoryInfo assets = new(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(assets.FullName, "ModResources")))
        {
            assets = assets.Parent ?? throw new DirectoryNotFoundException();
        }

        return Path.Combine(assets.FullName, "ModResources", "Rise");
    }

    [Theory]
    [InlineData(DropRateVariant.Balanced)]
    [InlineData(DropRateVariant.NotSoBalanced)]
    [InlineData(DropRateVariant.Unbalanced)]
    public async Task DropRatesUninstallsWithoutRememberingTheVariant(DropRateVariant variant)
    {
        (GameModCatalog? catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler>? handlers) = RiseModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("rise"), mod => mod.Id == "drop-rates-enhanced");
        IModHandler handler = handlers[("rise", mod.Id)];
        IConfigurableMod<DropRatesOptions> configurable = Assert.IsAssignableFrom<IConfigurableMod<DropRatesOptions>>(handler);
        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("rise", "test", game.FullName), mod);
            Assert.Equal(ModOperationCode.Blocked, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModOperationCode.Succeeded, (await configurable.InstallAsync(context, new(variant), default)).Code);
            IModHandler fresh = RiseModRegistration.Create(ResourceRoot()).Handlers[("rise", mod.Id)];
            Assert.Equal(ModInstallationStatus.Installed, await fresh.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await fresh.UninstallAsync(context, default)).Code);
            Assert.Empty(game.GetFiles());
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task RiseRegistrationAndDeployment()
    {
        (GameModCatalog? catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler>? handlers) = RiseModRegistration.Create(ResourceRoot());
        Assert.Equal(20, catalog.GetMods("rise").Count);
        Assert.Equal(20, handlers.Count);
        Assert.Empty(catalog.GetMods("other"));
        Assert.DoesNotContain(("rise", "kill-cam"), handlers.Keys);
        ModItemModel mod = catalog.GetMods("rise")[0];
        IModHandler handler = handlers[("rise", mod.Id)];
        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("rise", "test", game.FullName), mod);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            await File.WriteAllTextAsync(Path.Combine(game.FullName, "dinput8.dll"), "different");
            Assert.Equal(ModInstallationStatus.Legacy, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Blocked, (await handler.UninstallAsync(context, default)).Code);
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task WirebugFlightDeploysToReframeworkAutorun()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            RiseModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == "wirebug-flight");
        Assert.Equal("1.4.1", mod.Version);
        Assert.Equal(["reframework"], mod.PrerequisiteIds);
        Assert.Equal("Makes the cooldown for your second wirebug tiny whenever outside battle.", mod.Description);
        Assert.Equal(
            "This mod will automatically disable itself whenever you're fighting. You can make the mod stay enabled during fights too through the REFramework menu > Script Generated UI > Wirebug Flight. This config is saved between restarts, and is on by default.",
            mod.Details);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            IModHandler handler = handlers[("rise", mod.Id)];
            ModOperationContext context = new(new GameInstallation("rise", "test", game.FullName), mod);
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);

            string source = Path.Combine(ResourceRoot(), "Wirebug Flight", "reframework", "autorun", "wirebug_flight.lua");
            string deployed = Path.Combine(game.FullName, "reframework", "autorun", "wirebug_flight.lua");
            Assert.Equal(await File.ReadAllBytesAsync(source), await File.ReadAllBytesAsync(deployed));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.False(File.Exists(deployed));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task RewardMultiplierDeploysCompleteResourceTree()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            RiseModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == "reward-multiplier");
        Assert.Equal("Reward Multiplier", mod.Name);
        Assert.Equal("1.2", mod.Version);
        Assert.Equal(["reframework"], mod.PrerequisiteIds);
        Assert.Equal(
            "Lets you modify game reward multipliers for money, Kamura Points, EXP, Master Rank EXP, and Anomaly Research Points.",
            mod.Description);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            IModHandler handler = handlers[("rise", mod.Id)];
            ModOperationContext context = new(new GameInstallation("rise", "test", game.FullName), mod);
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);

            string sourceRoot = Path.Combine(ResourceRoot(), "Reward Multiplier");
            string[][] files =
            [
                ["reframework", "autorun", "Reward Multiplier.lua"],
                ["reframework", "data", "Reward Multiplier", "config.json"]
            ];
            foreach (string[] relativePath in files)
            {
                string source = Path.Combine([sourceRoot, .. relativePath]);
                string deployed = Path.Combine([game.FullName, .. relativePath]);
                Assert.Equal(await File.ReadAllBytesAsync(source), await File.ReadAllBytesAsync(deployed));
            }

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.False(File.Exists(Path.Combine(game.FullName, "reframework", "autorun", "Reward Multiplier.lua")));
            Assert.False(File.Exists(Path.Combine(game.FullName, "reframework", "data", "Reward Multiplier", "config.json")));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task VersionedInstallUpdatesOwnedFilesAndBlocksModifiedFiles()
    {
        string stateDirectory = Directory.CreateTempSubdirectory().FullName;
        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            string statePath = Path.Combine(stateDirectory, "mod-installations.json");
            string target = Path.Combine(game.FullName, "dinput8.dll");
            await File.WriteAllTextAsync(target, "old payload");
            (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
                RiseModRegistration.Create(ResourceRoot(), stateStore: new(statePath));
            ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == "reframework");
            GameInstallation installation = new("rise", "test", game.FullName);
            ModOperationContext context = new(installation, mod);

            InstalledModState previous = new("rise", game.FullName, mod.Id, "1.0",
                [new("dinput8.dll", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("old payload"))))]);
            await File.WriteAllTextAsync(statePath, JsonSerializer.Serialize(new[] { previous }));

            IModHandler handler = handlers[("rise", mod.Id)];
            Assert.Equal(ModInstallationStatus.UpdateAvailable,
                await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed,
                await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "REFramework", "dinput8.dll")),
                await File.ReadAllBytesAsync(target));

            await File.WriteAllTextAsync(target, "user modified");
            Assert.Equal(ModInstallationStatus.Modified,
                await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Blocked, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModOperationCode.Blocked, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal("user modified", await File.ReadAllTextAsync(target));
        }
        finally
        {
            Directory.Delete(stateDirectory, recursive: true);
            game.Delete(true);
        }
    }

    [Fact]
    public async Task CancelledTrackedUpdateRestoresReplacedAndDeletedFiles()
    {
        string stateDirectory = Directory.CreateTempSubdirectory().FullName;
        DirectoryInfo game = Directory.CreateTempSubdirectory();
        using CancellationTokenSource cancellation = new();
        try
        {
            string statePath = Path.Combine(stateDirectory, "mod-installations.json");
            string target = Path.Combine(game.FullName, "dinput8.dll");
            await File.WriteAllTextAsync(target, "old payload");
            (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
                RiseModRegistration.Create(ResourceRoot(), stateStore: new(statePath));
            ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == "reframework");
            GameInstallation installation = new("rise", "test", game.FullName);
            ModOperationContext context = new(installation, mod);

            const int obsoleteFileCount = 3000;
            string oldHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("obsolete payload")));
            string obsoleteDirectory = Path.Combine(game.FullName, "obsolete");
            _ = Directory.CreateDirectory(obsoleteDirectory);
            List<InstalledModFile> oldFiles =
            [
                new("dinput8.dll", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("old payload"))))
            ];
            for (int i = 0; i < obsoleteFileCount; i++)
            {
                string relativePath = Path.Combine("obsolete", $"{i}.dll");
                await File.WriteAllTextAsync(Path.Combine(game.FullName, relativePath), "obsolete payload");
                oldFiles.Add(new(relativePath, oldHash));
            }

            ModInstallStateStore store = new(statePath);
            store.Save(installation, mod with { Version = "1.0" }, oldFiles);

            Task cancelWhenReplaced = Task.Run(async () =>
            {
                while (!cancellation.IsCancellationRequested)
                {
                    try
                    {
                        if (await File.ReadAllTextAsync(target) != "old payload")
                        {
                            cancellation.Cancel();
                            return;
                        }
                    }
                    catch (IOException) { }

                    await Task.Delay(1);
                }
            });

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => handlers[("rise", mod.Id)].InstallAsync(context, cancellation.Token));
            await cancelWhenReplaced.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.Equal("old payload", await File.ReadAllTextAsync(target));
            Assert.All(oldFiles.Skip(1), file =>
                Assert.True(File.Exists(Path.Combine(game.FullName, file.RelativePath))));
            Assert.Equal("1.0", store.Get(installation, mod)!.Version);
        }
        finally
        {
            cancellation.Cancel();
            Directory.Delete(stateDirectory, recursive: true);
            game.Delete(true);
        }
    }

    [Fact]
    public async Task FailedStateSaveRestoresTrackedUpdateFiles()
    {
        string stateDirectory = Directory.CreateTempSubdirectory().FullName;
        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            string statePath = Path.Combine(stateDirectory, "mod-installations.json");
            string target = Path.Combine(game.FullName, "dinput8.dll");
            string obsolete = Path.Combine(game.FullName, "obsolete.dll");
            await File.WriteAllTextAsync(target, "old payload");
            await File.WriteAllTextAsync(obsolete, "obsolete payload");
            (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
                RiseModRegistration.Create(ResourceRoot(), stateStore: new(statePath));
            ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == "reframework");
            GameInstallation installation = new("rise", "test", game.FullName);
            ModOperationContext context = new(installation, mod);
            ModInstallStateStore store = new(statePath);
            store.Save(installation, mod with { Version = "1.0" },
            [
                new("dinput8.dll", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("old payload")))),
                new("obsolete.dll", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("obsolete payload"))))
            ]);

            File.SetAttributes(statePath, File.GetAttributes(statePath) | FileAttributes.ReadOnly);
            await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(
                () => handlers[("rise", mod.Id)].InstallAsync(context, default));

            Assert.Equal("old payload", await File.ReadAllTextAsync(target));
            Assert.Equal("obsolete payload", await File.ReadAllTextAsync(obsolete));
            Assert.Equal("1.0", store.Get(installation, mod)!.Version);
        }
        finally
        {
            string statePath = Path.Combine(stateDirectory, "mod-installations.json");
            if (File.Exists(statePath))
            {
                File.SetAttributes(statePath, FileAttributes.Normal);
            }

            Directory.Delete(stateDirectory, recursive: true);
            game.Delete(true);
        }
    }

    [Fact]
    public async Task MatchingLegacyPayloadIsAdoptedAndConflictingLegacyPayloadIsNotOverwritten()
    {
        string statePath = Path.Combine(Directory.CreateTempSubdirectory().FullName, "mod-installations.json");
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            RiseModRegistration.Create(ResourceRoot(), stateStore: new(statePath));
        ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == "reframework");
        IModHandler handler = handlers[("rise", mod.Id)];
        string source = Path.Combine(ResourceRoot(), "REFramework", "dinput8.dll");

        DirectoryInfo matchingGame = Directory.CreateTempSubdirectory();
        DirectoryInfo conflictingGame = Directory.CreateTempSubdirectory();
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(matchingGame.FullName, "dinput8.dll"), await File.ReadAllBytesAsync(source));
            ModOperationContext matching = new(new("rise", "matching", matchingGame.FullName), mod);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(matching, default));
            Assert.NotNull(new ModInstallStateStore(statePath).Get(matching.Installation, mod));

            await File.WriteAllTextAsync(Path.Combine(conflictingGame.FullName, "dinput8.dll"), "unknown legacy content");
            ModOperationContext conflicting = new(new("rise", "conflicting", conflictingGame.FullName), mod);
            Assert.Equal(ModInstallationStatus.Legacy, await handler.CheckInstallationStatusAsync(conflicting, default));
            ModOperationResult update = await handler.InstallAsync(conflicting, default);
            Assert.Equal(ModOperationCode.Succeeded, update.Code);
            const string backupPrefix = "Existing files backed up to ";
            Assert.StartsWith(backupPrefix, update.Message);
            string backupPath = update.Message![backupPrefix.Length..^1];
            Assert.Equal("unknown legacy content",
                await File.ReadAllTextAsync(Path.Combine(backupPath, "dinput8.dll")));
            Assert.Equal(ModInstallationStatus.Installed,
                await handler.CheckInstallationStatusAsync(conflicting, default));
        }
        finally
        {
            matchingGame.Delete(true);
            conflictingGame.Delete(true);
            Directory.Delete(Path.GetDirectoryName(statePath)!, recursive: true);
        }
    }

    [Fact]
    public void RiseModDetailsIncludeUsageInformation()
    {
        GameModCatalog catalog = RiseModRegistration.Create(ResourceRoot()).Catalog;
        Dictionary<string, string> expectedDetails =
        new()
        {
            ["vip-dango-ticket"] = "Set Hopping Skewer Levels",
            ["auto-likes"] = "Auto Send:",
            ["better-matchmaking"] = "Custom In-Game Mod Menu API",
            ["fast-return"] = "HOME/L3",
            ["charm-editor"] = "Zenny and Kamura Points",
            ["drop-rates-enhanced"] = "Not so Balanced: 2x target rewards",
            ["mhr-overlay"] = "1080p",
            ["item-set-auto-resupply"] = "Reload Item Set List",
            ["teleport"] = "invincible for three seconds"
        };

        foreach ((string modId, string expectedDetail) in expectedDetails)
        {
            ModItemModel mod = Assert.Single(catalog.GetMods("rise"), entry => entry.Id == modId);
            Assert.Contains(expectedDetail, mod.Details);
        }
    }

    [Fact]
    public async Task VipDangoTicketDeploysToReframeworkAutorun()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) = RiseModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("rise"), mod => mod.Id == "vip-dango-ticket");
        Assert.Equal("VIP Dango Ticket", mod.Name);
        Assert.Equal("Makes Dango Tickets give 100% activation rate to all Dango. Also optionally enables infinite Dango Tickets, all Daily Dango, or customized Hopping Skewer levels.", mod.Description);
        Assert.Equal(new[] { "reframework", "reframework-direct2d" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("rise", "test", game.FullName), mod);
            Assert.Equal(ModOperationCode.Succeeded, (await handlers[("rise", mod.Id)].InstallAsync(context, default)).Code);
            string deployedPath = Path.Combine(game.FullName, "reframework", "autorun", "VIP_Dango_Ticket.lua");
            Assert.Equal(
                await File.ReadAllTextAsync(Path.Combine(ResourceRoot(), "VIP Dango Ticket", "VIP_Dango_Ticket.lua")),
                await File.ReadAllTextAsync(deployedPath));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task ItemSetAutoResupplyDeploysToReframework()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) = RiseModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("rise"), mod => mod.Id == "item-set-auto-resupply");
        Assert.Equal("Item Set Auto Resupply", mod.Name);
        Assert.Equal("Automatically resupply at the end of a mission according to a preset combination of item sets.", mod.Description);
        Assert.Equal(new[] { "reframework", "reframework-direct2d" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("rise", "test", game.FullName), mod);
            Assert.Equal(ModOperationCode.Succeeded, (await handlers[("rise", mod.Id)].InstallAsync(context, default)).Code);
            foreach (string relativePath in new[]
            {
                Path.Combine("autorun", "itemSetAutoResupply.lua"),
                Path.Combine("fonts", "NotoSansSC-Regular.otf")
            })
            {
                Assert.Equal(
                    await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Item Set Auto Resupply", relativePath)),
                    await File.ReadAllBytesAsync(Path.Combine(game.FullName, "reframework", relativePath)));
            }
        }
        finally { game.Delete(true); }
    }
}
