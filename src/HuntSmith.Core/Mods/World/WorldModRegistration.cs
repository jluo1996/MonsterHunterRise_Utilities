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
        ModItemModel mod = new(game, "seamless-coop", "Seamless Coop",
            "Keep your party together through quests, Expeditions, story moments, and time back in town.");
        IModHandler handler = new PayloadHandler([() => FileDeployment.Load(root, "Seamless Coop", "")]);
        return (new GameModCatalog([new(game, "Monster Hunter: World")], [mod]),
            new Dictionary<(string GameId, string ModId), IModHandler> { [(game, mod.Id)] = handler });
    }
}
