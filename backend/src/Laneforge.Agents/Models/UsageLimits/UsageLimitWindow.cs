namespace Laneforge.Agents.Models.UsageLimits;

public sealed record UsageLimitWindow(string Id, UsageLimitWindowKind Kind, string Label, double UsedPercent, DateTimeOffset? ResetsAt, int? WindowMinutes);
