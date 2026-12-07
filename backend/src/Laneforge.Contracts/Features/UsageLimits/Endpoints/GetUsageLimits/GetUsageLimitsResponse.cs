using Laneforge.Contracts.Features.UsageLimits.Models;

namespace Laneforge.Contracts.Features.UsageLimits.Endpoints.GetUsageLimits;

public sealed record GetUsageLimitsResponse(IReadOnlyList<UsageLimitsSnapshotContract> Providers);
