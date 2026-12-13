namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeWait;

internal sealed record ClaudeCodeWaitCommand(string SessionId) : ICommand<string?>;
