using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.Costs.Models;

public sealed record UsageLimitsSnapshotContract(
    string AgentId,
    UsageLimitStateContract State,
    string? Plan,
    IReadOnlyList<UsageLimitWindowContract> Windows,
    UsageLimitCreditsContract? Credits,
    bool LimitReached,
    DateTimeOffset? FetchedAt,
    DateTimeOffset? RefreshedAt,
    DisplayTextContract? Message);
