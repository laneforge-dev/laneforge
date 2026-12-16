using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Archive;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Unarchive;

internal sealed class UnarchiveSessionHandler(
    ILaneforgeStore store,
    IRuntimeLocks locks,
    SessionArchiving archiving,
    SessionViews views) : ICommandHandler<UnarchiveSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(UnarchiveSessionCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(command.SessionId), cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        return session.ArchivedAt is null
            ? await views.ToContractAsync(session, cancellationToken)
            : await views.ToContractAsync(await archiving.SetArchivedAtAsync(session.Id, null, cancellationToken), cancellationToken);
    }
}
