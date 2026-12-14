using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Rise;
using HuntSmith.Core.Operations;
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
        Assert.Equal(18, catalog.GetMods("rise").Count);
        Assert.Equal(18, handlers.Count);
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
            Assert.Equal(ModInstallationStatus.Installed, await handler.CheckInstallationStatusAsync(context, default));
            Assert.Equal(ModOperationCode.Blocked, (await handler.UninstallAsync(context, default)).Code);
        }
        finally { game.Delete(true); }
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
