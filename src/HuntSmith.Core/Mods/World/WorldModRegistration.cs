using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;

namespace HuntSmith.Core.Mods.World;

public static class WorldModRegistration
{
    public static (GameModCatalog Catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> Handlers)
        Create(string resourceRoot, ModInstallStateStore? stateStore = null)
    {
        const string game = "world";
        string root = Path.GetFullPath(resourceRoot);
        ModVersionManifest versions = ModVersionManifest.Load(root);
        ModItemModel CreateMod(string id, string name, string description)
        {
            return new(game, id, name, description) { Version = versions.GetVersion(id) };
        }

        ModItemModel loader = CreateMod("strackers-loader", "Stracker's Loader",
            "Restores full nativePC functionality.");
        IModHandler loaderHandler = new PayloadHandler([() => FileDeployment.Load(root, "Stracker's Loader", "")], stateStore);

        ModItemModel seamlessCoop = CreateMod("seamless-coop", "Seamless Coop",
            "Keep your party together through quests, Expeditions, story moments, and time back in town.") with
        {
            Details = "Joining\n" +
                "Join automatically. A friend posts a quest, Investigation or Expedition, and you come along. The Guiding Lands too.\n" +
                "Story quests from the start. Join before the cutscene that normally unlocks multiplayer.\n" +
                "Join a hunt in progress. Catch up to a leader already out in the field, or still watching the quest's opening, and arrive together.\n" +
                "Choose who you follow. The session host by default, or whoever posts first. Only your Steam friends, unless you say otherwise.\n\n" +
                "Playing together\n" +
                "One quest for everyone. Land at the leader's camp. Escort NPCs, carts, pop-ups and story monsters play out the same for the whole party.\n" +
                "Ride together. Fly out to Zorah Magdaros with the Mernos as a party.\n" +
                "Never lost below the map. Fall through the world and you are put back beside your party.\n" +
                "See your party in town. Hang out together in Astera and the Research Base, each with your own Poogie.\n\n" +
                "The story, shared\n" +
                "Watch cutscenes together. Story cutscenes play for the whole party. Press X to vote to skip: once everyone has voted, it is skipped for all.\n" +
                "Stay in step. While your story is close to your leader's, it keeps up with theirs, and optional quests open for one of you open for all.\n" +
                "Research together. High Rank \"???\" tracks are shared, and every research bar goes to the party's best.\n" +
                "The Grimalkyne for everyone. Each of you befriends the tribes and earns their gadgets, in anyone's Expedition.\n\n" +
                "Your save\n" +
                "Saved when you get home. Your game saves when you are back in town from a quest or an Expedition.\n" +
                "Nothing goes missing. Rewards, gifts and quests your story has earned are restored in town if your save is missing them, the game's own way.\n" +
                "SOS flares stay open to you. Assignments you beat as a friend's guest can still be joined from their flares.\n" +
                "Steam Cloud stays in sync, with no conflict after a quest.\n\n" +
                "A small panel keeps everyone informed. Who has the mod, what the party is doing, and the settings, in nine languages, following the one Steam runs the game in."
        };
        IModHandler seamlessCoopHandler = new PayloadHandler([() => FileDeployment.Load(root, "Seamless Coop", "")], stateStore);

        ModItemModel unlockAllLayeredArmors = CreateMod("unlock-all-layered-armors", "Unlock All Layered Armors (beta)",
            "Unlock all layered armors as soon as you unlock the layered armor feature. NOTE: This requires Iceborne and unlocking the guiding lands.");
        IModHandler unlockAllLayeredArmorsHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Unlock all layered armors", "")], stateStore);

        ModItemModel cameraDistanceChange = CreateMod("camera-distance-change", "Camera Distance Change",
            "Changes FOV.") with
        {
            Details = "NOTE: MUST CHANGE CAMERA DISTANCE TO CLOSE.",
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler cameraDistanceChangeHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Camera Distance change", "")], stateStore);

        ModItemModel oneTouchGathering = CreateMod("one-touch-gathering", "One-Touch Gathering",
            "A quick touch for supported gathering, mining, carving, and monster tracks. Collects all remaining rewards from the current target through native game routines.") with
        {
            Details = "A single interaction collects the remaining rewards from the current gathering point, mining outcrop, monster corpse, severed tail, or supported environmental remains. Long monster-track collection animations are also shortened.\n\n" +
                "Rewards follow the game’s native collection routines. The mod does not multiply a single reward, change drop rates, or automatically collect nearby objects.",
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler oneTouchGatheringHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "OneTouchGathering", "")], stateStore);

        ModItemModel facilityDialoguesSkip = CreateMod("facility-dialogues-skip", "Facility Dialogues Skip",
            "Skips facility dialogues.") with
        {
            Details = "This mod just skips annoying facility dialogues and opens the menu. Works with vendors (provision and weapon), resource center, botanical research, ecological research, smithy and melder.\n\n" +
                "The mod should only skip chit-chat and keep quest and tutorial lines.",
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler facilityDialoguesSkipHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Facility Dialogues Skip", "")], stateStore);

        ModItemModel bowTeleport = CreateMod("bow-teleport", "Bow Teleport",
            "Teleport to targeted monster with bow gesture.") with
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler bowTeleportHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Bow Teleport", "")], stateStore);

        ModItemModel monsterLocationReveal = CreateMod("monster-location-reveal", "Monster Location Reveal",
            "Reveal monster locations before finding them.") with
        {
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler monsterLocationRevealHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "Monster Location Reveal", "")], stateStore);

        ModItemModel animationSkip = CreateMod("animation-skip", "Animation Skip",
            "Skips animations between menus, before and after loading screens, when choosing a quest, etc.") with
        {
            Details = "What it changes:\n" +
                "- Opening and closing of every game screen: Start menu, item box, smithy, quest board, canteen, dialogs, notices, title and logo screens.\n" +
                "- Animations inside an open screen that end on their own: tab and page changes, result tallies, the loading screen's own animations.\n" +
                "- Animations the game waits for before it takes input, such as the title screen's intro at start-up.\n" +
                "- Menu lists: all rows of lists such as the item box commands and the Start menu tabs appear and disappear together instead of one after another.\n" +
                "- Fades to and from black: between areas, when departing on a quest, when returning from one.\n" +
                "- Scripted camera moves, such as the zoom into the quest board and other facilities, and the camera's waits at the quest board and the quest counter.\n\n" +
                "What it leaves alone:\n" +
                "- The countdown after a quest ends, and other timers.\n" +
                "- NPC dialogue subtitles.\n" +
                "- Anything while you're out on a quest, from departure until you're back in the hub.\n" +
                "- Cutscenes.\n" +
                "- Loading itself, which takes as long as your disk needs.\n" +
                "- Looping animations that play while a screen waits for you, such as the cursor.\n" +
                "- Animations inside the HUD and the pickup logs, so timed messages stay readable. You can change this.",
            PrerequisiteIds = ["strackers-loader"]
        };
        IModHandler animationSkipHandler =
            new PayloadHandler([() => FileDeployment.Load(root, "AnimationSkip", "")], stateStore);

        ModItemModel fastReturn = CreateMod("fast-return", "Fast Return",
            "Skip the quest return timer.") with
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
            new PayloadHandler([() => FileDeployment.Load(root, "FastResult", "")], stateStore);

        versions.ValidateAllUsed();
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
