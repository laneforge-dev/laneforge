namespace Laneforge.Agents.Models.Catalog;

public sealed record AgentModelCatalog(IReadOnlyList<string> DefaultEffortLevels, IReadOnlyList<AgentModel> Models)
{
    public static AgentModelCatalog Unavailable { get; } = new([], []) { IsAvailable = false };

    public bool IsAvailable { get; init; } = true;
}
