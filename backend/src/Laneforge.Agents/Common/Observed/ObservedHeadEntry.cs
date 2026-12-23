namespace Laneforge.Agents.Common.Observed;

internal readonly record struct ObservedHeadEntry(long Size, DateTimeOffset ChangedAt, ObservedSessionHead? Head);
