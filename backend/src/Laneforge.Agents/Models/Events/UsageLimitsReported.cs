namespace Laneforge.Agents.Models.Events;

public sealed record UsageLimitsReported(UsageLimitReading Reading) : AgentEvent;
