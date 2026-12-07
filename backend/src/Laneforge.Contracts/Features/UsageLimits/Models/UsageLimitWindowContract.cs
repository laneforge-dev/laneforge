namespace Laneforge.Contracts.Features.UsageLimits.Models;

public sealed record UsageLimitWindowContract(
    string Id,
    UsageLimitWindowKindContract Kind,
    string Label,
    double UsedPercent,
    DateTimeOffset? ResetsAt,
    int? WindowMinutes);
