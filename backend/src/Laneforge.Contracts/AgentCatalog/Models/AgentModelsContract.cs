namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record AgentModelsContract(string AgentId, IReadOnlyList<string> DefaultEffortLevels, IReadOnlyList<AgentModelContract> Models);
