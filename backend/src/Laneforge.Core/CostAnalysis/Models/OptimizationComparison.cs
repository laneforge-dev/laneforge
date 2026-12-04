namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record OptimizationComparison(
    AgentVendor Vendor,
    string Model,
    int StandardSamples,
    double? StandardOutputTokens,
    int ConciseSamples,
    double ConciseOutputTokens,
    int OptimizedSamples,
    double? OptimizedOutputTokens);
