namespace Laneforge.Agents.Models.Launcher;

public sealed record AgentLaunchReport(AgentId Agent, string? ExternalSessionId, Guid LaunchId, int ProcessId, AgentLaunchPhase Phase);
