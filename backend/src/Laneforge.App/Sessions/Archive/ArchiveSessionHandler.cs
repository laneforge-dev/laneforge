using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Archive;

internal sealed class ArchiveSessionHandler(
    ILaneforgeStore store,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    SessionArchiving archiving,
    SessionViews views,
    TimeProvider time) : ICommandHandler<ArchiveSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ArchiveSessionCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(command.SessionId), cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.ArchivedAt is not null)
        {
            return await views.ToContractAsync(session, cancellationToken);
        }

        if (session.Kind == AgentSessionKindContract.Managed
            && (liveSessions.IsLive(session.Id) || session.Status is AgentSessionStatusContract.Starting or AgentSessionStatusContract.Running))
        {
            throw new SessionArchiveActiveException(session.Id);
        }

        return await views.ToContractAsync(await archiving.SetArchivedAtAsync(session.Id, time.GetUtcNow(), cancellationToken), cancellationToken);
    }
}
