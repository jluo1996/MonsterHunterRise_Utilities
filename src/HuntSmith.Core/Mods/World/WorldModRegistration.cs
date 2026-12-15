using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;

namespace HuntSmith.Core.Mods.World;

public static class WorldModRegistration
{
    public static (GameModCatalog Catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> Handlers)
        Create(string resourceRoot)
    {
        const string game = "world";
        string root = Path.GetFullPath(resourceRoot);
        ModItemModel loader = new(game, "strackers-loader", "Stracker's Loader",
            "Restores full nativePC functionality.");
        IModHandler loaderHandler = new PayloadHandler([() => FileDeployment.Load(root, "Stracker's Loader", "")]);

        ModItemModel seamlessCoop = new(game, "seamless-coop", "Seamless Coop",
            "Keep your party together through quests, Expeditions, story moments, and time back in town.");
        IModHandler seamlessCoopHandler = new PayloadHandler([() => FileDeployment.Load(root, "Seamless Coop", "")]);

        ModItemModel unlockAllLayeredArmors = new(game, "unlock-all-layered-armors", "Unlock All Layered Armors",
            "Unlock all layered armors as soon as you unlock the layered armor feature.");
        IModHandler unlockAllLayeredArmorsHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Unlock all layered armors", "")]);

        return (new GameModCatalog([new(game, "Monster Hunter: World")],
                [loader, seamlessCoop, unlockAllLayeredArmors]),
            new Dictionary<(string GameId, string ModId), IModHandler>
            {
                [(game, loader.Id)] = loaderHandler,
                [(game, seamlessCoop.Id)] = seamlessCoopHandler,
                [(game, unlockAllLayeredArmors.Id)] = unlockAllLayeredArmorsHandler
            });
    }
}
