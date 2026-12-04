using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Costs.Models;

public sealed record OptimizationComparisonContract(
    AgentVendorContract Vendor,
    string Model,
    int StandardSamples,
    double? StandardOutputTokens,
    int ConciseSamples,
    double ConciseOutputTokens,
    int OptimizedSamples,
    double? OptimizedOutputTokens);
