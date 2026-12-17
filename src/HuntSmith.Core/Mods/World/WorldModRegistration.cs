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

        ModItemModel unlockAllLayeredArmors = new(game, "unlock-all-layered-armors", "Unlock All Layered Armors (beta)",
            "Unlock all layered armors as soon as you unlock the layered armor feature. NOTE: This requires Iceborne and unlocking the guiding lands.");
        IModHandler unlockAllLayeredArmorsHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Unlock all layered armors", "")]);

        ModItemModel cameraDistanceChange = new(game, "camera-distance-change", "Camera Distance Change",
            "Changes FOV. NOTE: MUST CHANGE CAMERA DISTANCE TO CLOSE.");
        IModHandler cameraDistanceChangeHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Camera Distance change", "")]);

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

        ModItemModel bowTeleport = new(game, "bow-teleport", "Bow Teleport",
            "Teleport to targeted monster with bow gesture.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler bowTeleportHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Bow Teleport", "")]);

        ModItemModel monsterLocationReveal = new(game, "monster-location-reveal", "Monster Location Reveal",
            "Reveal monster locations before finding them.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler monsterLocationRevealHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Monster Location Reveal", "")]);

        ModItemModel animationSkip = new(game, "animation-skip", "Animation Skip",
            "Skips animations between menus, before and after loading screens, when choosing a quest, etc.")
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler animationSkipHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "AnimationSkip", "")]);

        ModItemModel fastReturn = new(game, "fast-return", "Fast Return",
            "Skip the quest return timer.")
        {
            Details = "This mod allows you to skip the quest return/wait timer when the result state is active.\n\n" +
                "Controls:\n" +
                "- Keyboard: Y key\n" +
                "- Xbox Controller: START / MENU\n" +
                "- Nintendo Switch Controller: + Button\n" +
                "- PlayStation Controller: OPTIONS Button\n\n" +
                "Features:\n" +
                "- Fast return timer skip\n" +
                "- Keyboard and controller support\n" +
                "- XInput-based controller input\n" +
                "- Lightweight DLL\n" +
                "- No chat message display",
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler fastReturnHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "FastResult", "")]);

        return (new GameModCatalog([new(game, "Monster Hunter: World")],
                [loader, seamlessCoop, unlockAllLayeredArmors, cameraDistanceChange, oneTouchGathering, facilityDialoguesSkip, bowTeleport, monsterLocationReveal, animationSkip, fastReturn]),
            new Dictionary<(string GameId, string ModId), IModHandler>
            {
                [(game, loader.Id)] = loaderHandler,
                [(game, seamlessCoop.Id)] = seamlessCoopHandler,
                [(game, unlockAllLayeredArmors.Id)] = unlockAllLayeredArmorsHandler,
                [(game, cameraDistanceChange.Id)] = cameraDistanceChangeHandler,
                [(game, oneTouchGathering.Id)] = oneTouchGatheringHandler,
                [(game, facilityDialoguesSkip.Id)] = facilityDialoguesSkipHandler,
                [(game, bowTeleport.Id)] = bowTeleportHandler,
                [(game, monsterLocationReveal.Id)] = monsterLocationRevealHandler,
                [(game, animationSkip.Id)] = animationSkipHandler,
                [(game, fastReturn.Id)] = fastReturnHandler
            });
    }
}
