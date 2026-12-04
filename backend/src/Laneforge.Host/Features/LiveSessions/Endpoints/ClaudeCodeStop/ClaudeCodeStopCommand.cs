namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeStop;

internal sealed record ClaudeCodeStopCommand(string SessionId) : ICommand<string?>;
