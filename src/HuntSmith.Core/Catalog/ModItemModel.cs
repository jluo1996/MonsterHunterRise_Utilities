namespace HuntSmith.Core.Catalog;

public sealed record ModItemModel(string GameId, string Id, string Name, string Description)
{
    public IReadOnlyList<string> PrerequisiteIds { get; init; } = [];
}
