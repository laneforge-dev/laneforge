namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeWait;

internal sealed record ClaudeCodeWaitCommand(string SessionId) : ICommand<string?>;
