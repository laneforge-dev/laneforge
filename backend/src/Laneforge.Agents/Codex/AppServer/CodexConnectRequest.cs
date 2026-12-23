namespace Laneforge.Agents.Codex.AppServer;

internal sealed record CodexConnectRequest(AgentSettings Settings, string? WorkingDirectory, CodexTransportPreference Preference);
