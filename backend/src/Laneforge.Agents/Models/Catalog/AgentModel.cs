namespace Laneforge.Agents.Models.Catalog;

public sealed record AgentModel(string Id, string DisplayName, IReadOnlyList<string> EffortLevels);
