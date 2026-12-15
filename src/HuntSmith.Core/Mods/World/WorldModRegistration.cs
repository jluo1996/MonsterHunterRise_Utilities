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

        ModItemModel customFov = new(game, "custom-fov", "Custom FOV",
            "A plugin that allows you to tweak the FOV (field of view) and other camera settings to your liking.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler customFovHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Custom FOV", "")]);

        ModItemModel oneTouchGathering = new(game, "one-touch-gathering", "One-Touch Gathering",
            "A quick touch for supported gathering, mining, carving, and monster tracks. Collects all remaining rewards from the current target through native game routines.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler oneTouchGatheringHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "OneTouchGathering", "")]);

        ModItemModel facilityDialoguesSkip = new(game, "facility-dialogues-skip", "Facility Dialogues Skip",
            "Skips facility dialogues.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler facilityDialoguesSkipHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Facility Dialogues Skip", "")]);

        ModItemModel bowTeleport = new(game, "bow-teleport", "Bow Teleport (experimental)",
            "Teleport to targeted monster with bow gesture.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler bowTeleportHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Bow Teleport", "")]);

        ModItemModel monsterLocationReveal = new(game, "monster-location-reveal", "Monster Location Reveal (experimental)",
            "Reveal monster locations before finding them.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler monsterLocationRevealHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Monster Location Reveal", "")]);

        return (new GameModCatalog([new(game, "Monster Hunter: World")],
                [loader, seamlessCoop, unlockAllLayeredArmors, customFov, oneTouchGathering, facilityDialoguesSkip, bowTeleport, monsterLocationReveal]),
            new Dictionary<(string GameId, string ModId), IModHandler>
            {
                [(game, loader.Id)] = loaderHandler,
                [(game, seamlessCoop.Id)] = seamlessCoopHandler,
                [(game, unlockAllLayeredArmors.Id)] = unlockAllLayeredArmorsHandler,
                [(game, customFov.Id)] = customFovHandler,
                [(game, oneTouchGathering.Id)] = oneTouchGatheringHandler,
                [(game, facilityDialoguesSkip.Id)] = facilityDialoguesSkipHandler,
                [(game, bowTeleport.Id)] = bowTeleportHandler,
                [(game, monsterLocationReveal.Id)] = monsterLocationRevealHandler
            });
    }
}
