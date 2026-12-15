namespace Laneforge.Contracts.Costs.Models;

public sealed record OptimizationComparisonContract(
    string Agent,
    string Model,
    int StandardSamples,
    double? StandardOutputTokens,
    int ConciseSamples,
    double ConciseOutputTokens,
    int OptimizedSamples,
    double? OptimizedOutputTokens);
