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
        void Add(string id, string name, string description, IModHandler handler, IReadOnlyList<string>? prerequisites = null)
        {
            mods.Add(new(game, id, name, description)
            {
                Version = versions.GetVersion(id),
                PrerequisiteIds = prerequisites ?? []
            });
            handlers.Add((game, id), handler);
        }
        void Fixed(string id, string name, string description, string folder, string destination = "",
            IReadOnlyList<string>? prerequisites = null)
        {
            Add(id, name, description,
                new PayloadHandler([() => FileDeployment.Load(root, folder, destination)], stateStore), prerequisites);
        }

        Fixed("reframework", "REFramework", "Modding framework for Rise.", "REFramework");
        Fixed("reframework-direct2d", "REFramework Direct2D", "Direct2D drawing support.", "REFramework Direct2D");
        Add("teleport", "Teleport", "Teleport using a configurable gesture.", new TeleportHandler(root, stateStore), frameworks);
        Fixed("spirit-birds", "Spirit Birds", "Changes Spiribird behavior.", "Spirit Birds", autorun, frameworks);
        Fixed("auto-argosy", "Auto Argosy", "Automates Argosy collection.", "Auto Argosy", autorun, frameworks);
        Fixed("auto-cohoot-nest", "Auto Cohoot Nest", "Automates Cohoot nest collection.", "Auto Cohoot Nest", autorun, frameworks);
        Fixed("item-set-auto-resupply", "Item Set Auto Resupply", "Automatically resupply at the end of a mission according to a preset combination of item sets.", "Item Set Auto Resupply", "reframework", frameworks);
        Fixed("mhr-overlay", "MHR Overlay", "Displays gameplay information in an overlay.", "MHR Overlay", prerequisites: frameworks);
        Add("drop-rates-enhanced", "Drop Rates Enhanced", "Changes drop rates with a choice of variants.", new DropRatesHandler(root, stateStore));
        Fixed("charm-editor", "Charm Editor", "Adds a charm editor.", "Charm Editor", "reframework/plugins", frameworks);
        Fixed("monster-weakness-icon-indicator", "Monster Weakness Icon Indicator", "Shows monster weaknesses on icons.", "Monster Weakness Icon Indicator");
        Fixed("fast-return", "Fast Return", "Shortens the end-of-quest sequence.", "Fast Return", "reframework", frameworks);
        Fixed("better-matchmaking", "Better Matchmaking", "Changes matchmaking behavior.", "Better Matchmaking", autorun, frameworks);
        Fixed("custom-in-game-mod-menu", "Custom In Game Mod Menu", "Adds an in-game mod menu.", "Custom In Game Mod Menu", autorun, frameworks);
        Fixed("skip-intro-logo", "Skip Intro Logo", "Skips startup logos.", "Skip Intro Logo", autorun, frameworks);
        Fixed("skip-dango-song", "Skip Dango Song", "Skips the Dango song.", "Skip Dango Song", autorun, frameworks);
        Fixed("vip-dango-ticket", "VIP Dango Ticket", "Makes Dango Tickets give 100% activation rate to all Dango. Also optionally enables infinite Dango Tickets, all Daily Dango, or customized Hopping Skewer levels.", "VIP Dango Ticket", autorun, frameworks);
        Fixed("auto-likes", "Auto Likes", "Automatically sends likes.", "AutoLikes", autorun, frameworks);
        versions.ValidateAllUsed();
        IEnumerable<GameDefinition> games = [new(game, "Monster Hunter Rise"), .. additionalGames ?? []];
        return (new GameModCatalog(games, mods), handlers);
    }
}
