namespace Laneforge.Contracts.Live.Models;

public sealed record LauncherReport(string AgentId, string? ExternalSessionId, Guid LaunchId, int Pid, LauncherPhase Phase);
