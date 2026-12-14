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
    public async Task SeamlessCoopRegistrationAndDeployment()
    {
        (GameModCatalog catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> handlers) =
            WorldModRegistration.Create(ResourceRoot());
        ModItemModel mod = Assert.Single(catalog.GetMods("world"));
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
}
