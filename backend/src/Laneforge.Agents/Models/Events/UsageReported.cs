namespace Laneforge.Agents.Models.Events;

public sealed record UsageReported(AgentUsage Usage, AgentCost Cost) : AgentEvent;
