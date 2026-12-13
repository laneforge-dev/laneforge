namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeSessionEnd;

internal sealed record ClaudeCodeSessionEndCommand(string SessionId) : ICommand;
