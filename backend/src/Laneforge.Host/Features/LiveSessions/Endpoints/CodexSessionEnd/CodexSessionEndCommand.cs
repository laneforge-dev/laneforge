namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionEnd;

internal sealed record CodexSessionEndCommand(string SessionId) : ICommand;
