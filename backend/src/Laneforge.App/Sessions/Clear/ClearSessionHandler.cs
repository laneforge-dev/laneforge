using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Clear;

internal sealed class ClearSessionHandler(
    ILaneforgeStore store,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    SessionStarter starter,
    SessionViews views) : ICommandHandler<ClearSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ClearSessionCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(command.SessionId), cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.Kind != AgentSessionKindContract.Managed)
        {
            throw new SessionNotManagedException(session.Id);
        }

        if (liveSessions.Find(session.Id) is { } live)
        {
            await starter.ReplaceAsync(live, cancellationToken);
        }

        var cleared = await starter.ApplyLifecycleAsync(session, [new SessionCleared(), new StatusChanged(AgentStatus.Idle, null, null)], cancellationToken);
        return await views.ToContractAsync(cleared, cancellationToken);
    }
}
