using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.World;
using HuntSmith.Core.Operations;
using Xunit;

namespace HuntSmith.Tests;

public sealed class WorldTests
{
    private static string ResourceRoot()
    {
        DirectoryInfo assets = new(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(assets.FullName, "ModResources")))
        {
            assets = assets.Parent ?? throw new DirectoryNotFoundException();
        }

        return Path.Combine(assets.FullName, "ModResources", "World");
    }

    [Fact]
    public async Task StrackersLoaderRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        Assert.Equal(8, catalog.GetMods("world").Count);
        ModItemModel mod = catalog.GetMods("world")[0];
        Assert.Equal("strackers-loader", mod.Id);
        Assert.Equal("Stracker's Loader", mod.Name);
        Assert.Equal("Restores full nativePC functionality.", mod.Description);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            foreach (string relativePath in new[]
            {
                "dinput8.dll",
                "loader.dll",
                "loader-config.json",
                Path.Combine("nativePC", "plugins", "MonsterLoader.dll"),
                Path.Combine("nativePC", "plugins", "QuestLoader.dll")
            })
            {
                Assert.Equal(
                    await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Stracker's Loader", relativePath)),
                    await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));
            }

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task SeamlessCoopRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "seamless-coop");
        Assert.Equal("Seamless Coop", mod.Name);
        Assert.Equal("Keep your party together through quests, Expeditions, story moments, and time back in town.", mod.Description);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            foreach (string relativePath in new[]
            {
                Path.Combine("nativePC", "plugins", "mhw-seamless-coop.dll"),
                "xinput9_1_0.dll"
            })
            {
                Assert.Equal(
                    await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Seamless Coop", relativePath)),
                    await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));
            }

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task UnlockAllLayeredArmorsRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "unlock-all-layered-armors");
        Assert.Equal("Unlock All Layered Armors", mod.Name);
        Assert.Equal("Unlock all layered armors as soon as you unlock the layered armor feature.", mod.Description);
        Assert.Empty(mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            string relativePath = Path.Combine("nativePC", "common", "equip", "armor.eq_crt");
            Assert.Equal(
                await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Unlock all layered armors", relativePath)),
                await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task CustomFovRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "custom-fov");
        Assert.Equal("Custom FOV", mod.Name);
        Assert.Equal("A plugin that allows you to tweak the FOV (field of view) and other camera settings to your liking.", mod.Description);
        Assert.Equal(new[] { "strackers-loader" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            foreach (string relativePath in new[]
            {
                Path.Combine("nativePC", "plugins", "CustomFOV.dll"),
                Path.Combine("nativePC", "plugins", "CustomFOV.toml")
            })
            {
                Assert.Equal(
                    await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Custom FOV", relativePath)),
                    await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));
            }

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task OneTouchGatheringRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "one-touch-gathering");
        Assert.Equal("One-Touch Gathering", mod.Name);
        Assert.Equal("A quick touch for supported gathering, mining, carving, and monster tracks. Collects all remaining rewards from the current target through native game routines.", mod.Description);
        Assert.Equal(new[] { "strackers-loader" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            foreach (string relativePath in new[]
            {
                Path.Combine("nativePC", "plugins", "OneTouchGathering.dll"),
                Path.Combine("nativePC", "plugins", "OneTouchGathering.ini")
            })
            {
                Assert.Equal(
                    await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "OneTouchGathering", relativePath)),
                    await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));
            }

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task FacilityDialoguesSkipRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "facility-dialogues-skip");
        Assert.Equal("Facility Dialogues Skip", mod.Name);
        Assert.Equal("Skips facility dialogues.", mod.Description);
        Assert.Equal(new[] { "strackers-loader" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            string relativePath = Path.Combine("nativePC", "plugins", "SmithySkip.dll");
            Assert.Equal(
                await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Facility Dialogues Skip", relativePath)),
                await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task BowTeleportRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        Assert.Equal(8, catalog.GetMods("world").Count);
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "bow-teleport");
        Assert.Equal("Bow Teleport (experimental)", mod.Name);
        Assert.Equal("Teleport to targeted monster with bow gesture.", mod.Description);
        Assert.Equal(new[] { "strackers-loader" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            string relativePath = Path.Combine("nativePC", "plugins", "BowTeleport.dll");
            Assert.Equal(
                await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Bow Teleport", relativePath)),
                await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }

    [Fact]
    public async Task MonsterLocationRevealRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        Assert.Equal(8, catalog.GetMods("world").Count);
        ModItemModel mod = Assert.Single(catalog.GetMods("world"), entry => entry.Id == "monster-location-reveal");
        Assert.Equal("Monster Location Reveal", mod.Name);
        Assert.Equal("Reveal monster locations before finding them.", mod.Description);
        Assert.Equal(new[] { "strackers-loader" }, mod.PrerequisiteIds);

        DirectoryInfo game = Directory.CreateTempSubdirectory();
        try
        {
            ModOperationContext context = new(new GameInstallation("world", "test", game.FullName), mod);
            IModHandler handler = handlers[("world", mod.Id)];
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Succeeded, (await handler.InstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));

            foreach (string relativePath in new[]
            {
                Path.Combine("nativePC", "plugins", "SowAll.dll"),
                Path.Combine("nativePC", "plugins", "MsgFilter.dll"),
                Path.Combine("nativePC", "plugins", "conf", "MsgFilter.json")
            })
            {
                Assert.Equal(
                    await File.ReadAllBytesAsync(Path.Combine(ResourceRoot(), "Monster Location Reveal", relativePath)),
                    await File.ReadAllBytesAsync(Path.Combine(game.FullName, relativePath)));
            }

            Assert.Equal(ModOperationCode.Succeeded, (await handler.UninstallAsync(context, default)).Code);
            Assert.Equal(ModInstallationStatus.NotInstalled, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Empty(game.GetFiles("*", SearchOption.AllDirectories));
        }
        finally { game.Delete(true); }
    }
}
