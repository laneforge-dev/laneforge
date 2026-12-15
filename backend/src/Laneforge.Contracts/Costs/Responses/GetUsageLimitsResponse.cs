using Laneforge.Contracts.Costs.Models;

namespace Laneforge.Contracts.Costs.Responses;

public sealed record GetUsageLimitsResponse(IReadOnlyList<UsageLimitsSnapshotContract> Agents);
