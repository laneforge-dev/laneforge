using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.UsageLimits.Models;

public sealed record UsageLimitsSnapshotContract(
    AgentVendorContract Provider,
    UsageLimitStateContract State,
    string? Plan,
    IReadOnlyList<UsageLimitWindowContract> Windows,
    UsageLimitCreditsContract? Credits,
    bool LimitReached,
    DateTimeOffset? FetchedAt,
    DateTimeOffset? RefreshedAt,
    string? Message);
