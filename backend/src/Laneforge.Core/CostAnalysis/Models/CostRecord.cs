namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostRecord(
    Guid SessionId,
    DateTimeOffset OccurredAt,
    AgentUsage? Usage,
    double? CostUsd,
    bool Estimated,
    string? Branch = null,
    Guid? RepositoryId = null,
    bool Retry = false);
