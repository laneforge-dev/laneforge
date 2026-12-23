using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Agents.Models.Events;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Interrupt;

internal sealed class InterruptSessionHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    PendingInputCoordinator pendingInputs,
    SessionStarter starter,
    SessionViews views) : ICommandHandler<InterruptSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(InterruptSessionCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(command.SessionId), cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.Kind != AgentSessionKindContract.Managed)
        {
            throw new SessionNotManagedException(session.Id);
        }

        if (liveSessions.Find(session.Id) is { } live)
        {
            await live.Session.InterruptAsync(cancellationToken);
            await using var work = unitOfWork.Begin();
            pendingInputs.ResolveAll(work, session.Id, PendingInputSourceContract.Managed, PendingInputStatusContract.Cancelled);
            live.ClearInputs();
            await work.CommitAsync(cancellationToken);
            session = await starter.ApplyLifecycleAsync(session, [new TurnInterrupted()], cancellationToken);
        }

        return await views.ToContractAsync(session, cancellationToken);
    }
}
