namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostInsight(
    string Kind,
    CostInsightSeverity Severity,
    Guid? SessionId,
    string Title,
    string Detail,
    double? SavingsUsd,
    bool Measured);
