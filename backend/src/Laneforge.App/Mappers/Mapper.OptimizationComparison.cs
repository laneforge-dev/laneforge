using Laneforge.App.Costs.Report;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static OptimizationComparisonContract Map(OptimizationComparison comparison) =>
        new(
            comparison.AgentId.Value,
            comparison.Model,
            comparison.StandardSamples,
            comparison.StandardOutputTokens,
            comparison.ConciseSamples,
            comparison.ConciseOutputTokens,
            comparison.OptimizedSamples,
            comparison.OptimizedOutputTokens);
}
