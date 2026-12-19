using HuntSmith.Core.Catalog;
using HuntSmith.Core.Mods.Deployment;
using HuntSmith.Core.Operations;
using System.Collections.ObjectModel;

namespace HuntSmith.Core.Mods.Rise;

public static class RiseModRegistration
{
    public static (GameModCatalog Catalog, IReadOnlyDictionary<(string GameId, string ModId), IModHandler> Handlers)
        Create(string resourceRoot, IEnumerable<GameDefinition>? additionalGames = null,
            ModInstallStateStore? stateStore = null)
    {
        const string game = "rise";
        const string autorun = "reframework/autorun";
        string root = Path.GetFullPath(resourceRoot);
        ModVersionManifest versions = ModVersionManifest.Load(root);
        List<ModItemModel> mods = [];
        Dictionary<(string, string), IModHandler> handlers = [];
        ReadOnlyCollection<string> frameworks = Array.AsReadOnly(new[] { "reframework", "reframework-direct2d" });
        void Add(string id, string name, string description, IModHandler handler, IReadOnlyList<string>? prerequisites = null,
            string? details = null)
        {
            mods.Add(new(game, id, name, description)
            {
                Version = versions.GetVersion(id),
                PrerequisiteIds = prerequisites ?? [],
                Details = details ?? ""
            });
            handlers.Add((game, id), handler);
        }
        void Fixed(string id, string name, string description, string folder, string destination = "",
            IReadOnlyList<string>? prerequisites = null, string? details = null)
        {
            Add(id, name, description,
                new PayloadHandler([() => FileDeployment.Load(root, folder, destination)], stateStore), prerequisites, details);
        }

        Fixed("reframework", "REFramework", "Modding framework for Rise.", "REFramework");
        Fixed("reframework-direct2d", "REFramework Direct2D", "Direct2D drawing support.", "REFramework Direct2D");
        Add("teleport", "Teleport", "Teleport using a configurable gesture.", new TeleportHandler(root, stateStore), frameworks,
            "You are invincible for three seconds after arriving.\nThe monster will not become alerted.");
        Fixed("spirit-birds", "Spirit Birds", "Changes Spiribird behavior.", "Spirit Birds", autorun, frameworks);
        Fixed("wirebug-flight", "Wirebug Flight",
            "Makes the cooldown for your second wirebug tiny whenever outside battle.", "Wirebug Flight",
            prerequisites: ["reframework"],
            details: "This mod will automatically disable itself whenever you're fighting. You can make the mod stay enabled during fights too through the REFramework menu > Script Generated UI > Wirebug Flight. This config is saved between restarts, and is on by default.");
        Fixed("auto-argosy", "Auto Argosy", "Automates Argosy collection.", "Auto Argosy", autorun, frameworks);
        Fixed("auto-cohoot-nest", "Auto Cohoot Nest", "Automates Cohoot nest collection.", "Auto Cohoot Nest", autorun, frameworks);
        Fixed("item-set-auto-resupply", "Item Set Auto Resupply", "Automatically resupply at the end of a mission according to a preset combination of item sets.", "Item Set Auto Resupply", "reframework", frameworks,
            "First use:\n" +
            "1. Open the REFramework menu and expand Script Generated UI. Open Item Set Auto Resupply.\n" +
            "2. Click Reload Item Set List to read your item sets.\n" +
            "3. Select the item set you want to use. The message \"Item Set Has Been Set To [xxx]\" confirms your selection is saved and the mod is working.\n\n" +
            "After selecting an item set, no further steps are needed. The mod will resupply automatically.");
        Fixed("mhr-overlay", "MHR Overlay", "Displays gameplay information in an overlay.", "MHR Overlay", prerequisites: frameworks,
            details: "Open REFramework (Insert by default), then go to Script Generated UI > MHR Overlay to customize the mod. Your settings are saved and loaded automatically.\n\n" +
                "Default values are designed for a 1080p screen.");
        Add("drop-rates-enhanced", "Drop Rates Enhanced", "Changes drop rates with a choice of variants.", new DropRatesHandler(root, stateStore),
            details: "Choose one of three versions, which increase the number of rewards per monster:\n\n" +
                "- Balanced: 1.5x target rewards (+3 to +4 rewards per monster)\n" +
                "- Not so Balanced: 2x target rewards (+4 to +8 rewards per monster)\n" +
                "- Unbalanced: 3x target rewards (+8 to +12 rewards per monster)");
        Fixed("reward-multiplier", "Reward Multiplier",
            "Lets you modify game reward multipliers for money, Kamura Points, EXP, Master Rank EXP, and Anomaly Research Points.",
            "Reward Multiplier", prerequisites: ["reframework"]);
        Fixed("charm-editor", "Charm Editor", "Adds a charm editor.", "Charm Editor", "reframework/plugins", frameworks,
            "Features:\n" +
            "- Edit charms: rarity, skills, skill levels, and slots.\n" +
            "- Get a specified amount of every item.\n" +
            "- Edit Zenny and Kamura Points.\n" +
            "- Edit the item box.");
        Fixed("monster-weakness-icon-indicator", "Monster Weakness Icon Indicator", "Shows monster weaknesses on icons.", "Monster Weakness Icon Indicator");
        Fixed("fast-return", "Fast Return", "Shortens the end-of-quest sequence.", "Fast Return", "reframework", frameworks,
            "If the script loads correctly, open REFramework (Insert by default) > Script Generated UI > Fast Return Settings to configure the mod.\n\n" +
            "A chat message appears during the carve timer showing which buttons can skip the timer and/or the following animation. When enabled in the settings, the default keys HOME/L3 skip the countdown and END/R3 skip the animation.\n\n" +
            "You can also configure keybinds and automatic skipping in the settings. Key and button combinations are supported; hold the desired combination for a few seconds.");
        Fixed("better-matchmaking", "Better Matchmaking", "Changes matchmaking behavior.", "Better Matchmaking", autorun, frameworks,
            "Configure the mod using either method:\n\n" +
            "REFramework menu:\n" +
            "1. Open REFramework (Insert by default).\n" +
            "2. Go to Script Generated UI > Better Matchmaking and adjust the settings.\n\n" +
            "Custom In-Game Mod Menu API (if installed):\n" +
            "1. Open the in-game Options Menu.\n" +
            "2. Open Mods Menu > Better Matchmaking and adjust the settings.");
        Fixed("custom-in-game-mod-menu", "Custom In Game Mod Menu", "Adds an in-game mod menu.", "Custom In Game Mod Menu", autorun, frameworks);
        Fixed("skip-intro-logo", "Skip Intro Logo", "Skips startup logos.", "Skip Intro Logo", autorun, frameworks);
        Fixed("skip-dango-song", "Skip Dango Song", "Skips the Dango song.", "Skip Dango Song", autorun, frameworks);
        Fixed("vip-dango-ticket", "VIP Dango Ticket", "Makes Dango Tickets give 100% activation rate to all Dango. Also optionally enables infinite Dango Tickets, all Daily Dango, or customized Hopping Skewer levels.", "VIP Dango Ticket", autorun, frameworks,
            "Better Dango Tickets\nWhen a Dango Ticket is applied, all your Dango are guaranteed to activate.\n\n" +
            "Infinite Dango Tickets\nEnable in the REFramework menu to preserve Dango Tickets (the number does not decrease on use), and/or make using them the default so you do not need to toggle it on each time you eat.\n\n" +
            "All Daily Dango\nEnable in the REFramework menu to make all Daily Dango available at all times.\n\n" +
            "Set Hopping Skewer Levels\nIndividually set the level adjustments for each of the three Dango when using a Hopping Skewer in Sunbreak.");
        Fixed("auto-likes", "Auto Likes", "Automatically sends likes.", "AutoLikes", autorun, frameworks,
            "Automatically sends a \"Like\" to party members when completing a quest in multiplayer.\n\n" +
            "Options:\n" +
            "- Enable: Whether to enable this mod (default: Enabled).\n" +
            "- Auto Send: Whether to send automatically (default: Enabled). If disabled, likes are not sent automatically and require user input; send with one input instead of a long press.\n" +
            "- Send Type:\n" +
            "  - Good: Rate all party members as \"Like\" (default).\n" +
            "  - NotGood: Do not rate all party members as \"Like\".");
        versions.ValidateAllUsed();
        IEnumerable<GameDefinition> games = [new(game, "Monster Hunter Rise"), .. additionalGames ?? []];
        return (new GameModCatalog(games, mods), handlers);
    }
}
