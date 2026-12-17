using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.ChangeMode;

internal sealed class ChangeSessionModeHandler(
    ILaneforgeStore store,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    SessionStarter starter,
    SessionViews views) : ICommandHandler<ChangeSessionModeCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ChangeSessionModeCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(command.SessionId), cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.Kind != AgentSessionKindContract.Managed)
        {
            throw new SessionNotManagedException(session.Id);
        }

        if ((session.Mode ?? AgentModes.Default) == command.Mode)
        {
            return await views.ToContractAsync(session, cancellationToken);
        }

        var changed = await starter.ApplyLifecycleAsync(session, [new ModeChanged(command.Mode)], cancellationToken);
        if (changed.Status != AgentSessionStatusContract.Running && liveSessions.Find(session.Id) is { } live)
        {
            await starter.ReplaceAsync(live, cancellationToken);
            changed = await store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken);
        }

        return await views.ToContractAsync(changed, cancellationToken);
    }
}
