using Laneforge.Core.PendingInputs.Models;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    public Task StopForDeletionAsync(Guid sessionId, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, async () =>
        {
            if (registry.Runs.TryGetValue(sessionId, out var live))
            {
                live.Replacing = true;
                await live.Run.StopAsync(cancellationToken);
                await live.Pump;
            }

            await pendingInputs.ResolveAllAsync(sessionId, PendingInputStatus.Cancelled);
            return true;
        }, cancellationToken);

    private async Task SignalDeletionAsync(Guid sessionId)
    {
        if ((await database.AgentSessions.FindAsync(sessionId, CancellationToken.None))?.LaneDeletionId is { } deletionId)
        {
            deletionSignals.Request(deletionId);
        }
    }
}
