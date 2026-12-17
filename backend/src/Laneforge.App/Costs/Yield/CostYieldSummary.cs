using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Yield;

internal sealed record CostYieldSummary(IReadOnlyDictionary<LaneYieldContract, double> Totals, IReadOnlyDictionary<Guid, LaneYieldContract> Sessions);
