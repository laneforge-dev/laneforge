namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionEnd;

internal sealed record ClaudeCodeSessionEndCommand(string SessionId) : ICommand;
