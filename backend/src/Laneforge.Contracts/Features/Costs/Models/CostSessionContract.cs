using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Costs.Models;

public sealed record CostSessionContract(
    Guid AgentId,
    string Title,
    Guid? RepositoryId,
    AgentVendorContract Vendor,
    string? Model,
    long Tokens,
    double CostUsd,
    CostSessionOutcomeContract Outcome,
    bool Deleted = false);
