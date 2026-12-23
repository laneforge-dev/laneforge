namespace Laneforge.Contracts.Costs.Models;

public sealed record UsageLimitWindowContract(
    string Id,
    UsageLimitWindowKindContract Kind,
    string Label,
    string? Scope,
    double UsedPercent,
    DateTimeOffset? ResetsAt,
    int? WindowMinutes,
    UsageLimitWindowStatusContract Status = UsageLimitWindowStatusContract.Current,
    DateTimeOffset? ObservedAt = null,
    UsageLimitSourceContract? Source = null);
