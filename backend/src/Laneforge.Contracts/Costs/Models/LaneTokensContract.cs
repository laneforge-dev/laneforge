using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Costs.Models;

public sealed record LaneTokensContract(
    Guid LaneId,
    Guid RepositoryId,
    string RepositoryName,
    string LaneName,
    string? Branch,
    LaneKind Kind,
    bool Removed,
    string AgentId,
    long Tokens,
    double? CostUsd,
    bool CostEstimated);
