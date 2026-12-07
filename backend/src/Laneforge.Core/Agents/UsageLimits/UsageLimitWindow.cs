namespace Laneforge.Core.Agents.UsageLimits;

internal sealed record UsageLimitWindow(
    string Id,
    UsageLimitWindowKind Kind,
    string Label,
    double UsedPercent,
    DateTimeOffset? ResetsAt,
    int? WindowMinutes);
