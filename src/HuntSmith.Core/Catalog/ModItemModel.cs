namespace HuntSmith.Core.Catalog;

public sealed record ModItemModel(string GameId, string Id, string Name, string Description)
{
    public string Version { get; init; } = "0.0";
    public string Details { get; init; } = "";
    public IReadOnlyList<string> PrerequisiteIds { get; init; } = [];
}
