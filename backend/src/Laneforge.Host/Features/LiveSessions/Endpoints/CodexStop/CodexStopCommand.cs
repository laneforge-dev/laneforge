namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexStop;

internal sealed record CodexStopCommand(string SessionId) : ICommand<string?>;
