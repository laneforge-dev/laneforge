using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Stop;

internal sealed class StopSessionHandler(
    ILaneforgeStore store,
    SessionLocks locks,
    LiveSessions liveSessions,
    SessionStarter starter,
    SessionViews views) : ICommandHandler<StopSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(StopSessionCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.Lifecycle.AcquireAsync(command.SessionId, cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.Kind != AgentSessionKindContract.Managed)
        {
            throw new SessionNotManagedException(session.Id);
        }

        if (liveSessions.Find(session.Id) is { } live)
        {
            await live.StopAsync(LiveStopReason.User, cancellationToken);
        }
        else if (SessionStatusMapping.IsActive(session.Status) || session.Status == AgentSessionStatusContract.Resumable)
        {
            await starter.ApplyLifecycleAsync(session, [new StatusChanged(AgentStatus.Stopped, null, null)], cancellationToken);
        }

        return await views.ToContractAsync(await store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken), cancellationToken);
    }
}
