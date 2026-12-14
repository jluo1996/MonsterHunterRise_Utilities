namespace HuntSmith.Core.Catalog;

public sealed class GameModCatalog
{
    private readonly Dictionary<string, IReadOnlyList<ModItemModel>> _mods;

    public GameModCatalog(IEnumerable<GameDefinition> games, IEnumerable<ModItemModel> mods)
    {
        Games = Array.AsReadOnly(games.ToArray());
        Dictionary<string, List<ModItemModel>> groups = Games.ToDictionary(game => game.Id, _ => new List<ModItemModel>(), StringComparer.Ordinal);
        HashSet<(string GameId, string ModId)> keys = [];
        foreach (ModItemModel mod in mods)
        {
            if (!groups.TryGetValue(mod.GameId, out List<ModItemModel>? group) || !keys.Add((mod.GameId, mod.Id)))
            {
                throw new ArgumentException($"Unknown game or duplicate mod: {mod.GameId}/{mod.Id}.", nameof(mods));
            }

            group.Add(mod);
        }

        _mods = groups.ToDictionary(pair => pair.Key,
            pair => (IReadOnlyList<ModItemModel>)pair.Value.AsReadOnly(), StringComparer.Ordinal);
    }

    public IReadOnlyList<GameDefinition> Games { get; }

    public IReadOnlyList<ModItemModel> GetMods(string gameId)
    {
        return _mods.TryGetValue(gameId, out IReadOnlyList<ModItemModel>? mods) ? mods : [];
    }
}
