namespace Laneforge.Contracts.Features.Agents.Models;

[EnumText]
public enum AgentSessionStatusContract
{
    [Text("starting")] Starting,
    [Text("running")] Running,
    [Text("idle")] Idle,
    [Text("stopped")] Stopped,
    [Text("failed")] Failed,
    [Text("resumable")] Resumable
}
