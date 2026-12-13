namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeSessionStart;

internal sealed record ClaudeCodeSessionStartCommand(string SessionId) : ICommand;
