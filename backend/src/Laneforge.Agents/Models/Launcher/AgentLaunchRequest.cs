namespace Laneforge.Agents.Models.Launcher;

public sealed record AgentLaunchRequest(IReadOnlyList<string> Arguments, string WorkingDirectory, AgentSettings Settings);
