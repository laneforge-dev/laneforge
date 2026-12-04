namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionStart;

internal sealed record CodexSessionStartCommand(string SessionId) : ICommand;
