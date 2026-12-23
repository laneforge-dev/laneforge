namespace Laneforge.Agents.Common.Observed;

internal readonly record struct ObservedDetailsEntry(long Size, DateTimeOffset ChangedAt, ObservedSessionDetails Details);
