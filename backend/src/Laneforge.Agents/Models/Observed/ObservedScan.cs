namespace Laneforge.Agents.Models.Observed;

public sealed record ObservedScan(DateTimeOffset ModifiedAfter, AgentSettings Settings);
