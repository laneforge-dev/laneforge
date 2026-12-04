namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionStart;

internal sealed record ClaudeCodeSessionStartCommand(string SessionId) : ICommand;
