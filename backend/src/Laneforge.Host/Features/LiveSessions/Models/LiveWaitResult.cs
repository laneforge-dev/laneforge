namespace Laneforge.Host.Features.LiveSessions.Models;

internal sealed record LiveWaitResult(IReadOnlyList<QueuedLiveMessage> Messages, bool Superseded);
