using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Costs.Report;

internal sealed record OptimizationComparison(
    AgentId AgentId,
    string Model,
    int StandardSamples,
    double? StandardOutputTokens,
    int ConciseSamples,
    double ConciseOutputTokens,
    int OptimizedSamples,
    double? OptimizedOutputTokens);
