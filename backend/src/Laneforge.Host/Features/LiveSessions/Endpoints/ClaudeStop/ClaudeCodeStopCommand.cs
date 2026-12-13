namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeStop;

internal sealed record ClaudeCodeStopCommand(string SessionId) : ICommand<string?>;
