using Laneforge.Contracts.Features.Costs.Models;

namespace Laneforge.Host.Features.Costs.Endpoints.GetCosts;

internal sealed record GetCostsQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    int TimeZoneOffsetMinutes,
    Guid? RepositoryId,
    AgentVendorContract? Vendor = null) : IQuery<CostSummaryContract>;
