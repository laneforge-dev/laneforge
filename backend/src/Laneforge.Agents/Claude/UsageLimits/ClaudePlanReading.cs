namespace Laneforge.Agents.Claude.UsageLimits;

internal sealed record ClaudePlanReading(string Executable, string? Plan, DateTimeOffset ReadAt);
