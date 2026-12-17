namespace Laneforge.Contracts.Costs.Models;

public sealed record CostSessionContract(
    Guid AgentId,
    string? Title,
    Guid? RepositoryId,
    string Agent,
    string? Model,
    long Tokens,
    double CostUsd,
    CostSessionOutcomeContract Outcome,
    bool Deleted = false);
