namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record AgentModelContract(string Id, string DisplayName, bool SupportsEffort, IReadOnlyList<string> EffortLevels);
