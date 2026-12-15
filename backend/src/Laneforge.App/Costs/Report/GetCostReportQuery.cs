using Laneforge.Contracts.Costs.Models;
using Mediator;

namespace Laneforge.App.Costs.Report;

public sealed record GetCostReportQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    int TimeZoneOffsetMinutes,
    Guid? RepositoryId,
    string? Agent) : IQuery<CostSummaryContract>;
