using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.MarkRead;

internal sealed class MarkSessionReadHandler(IUnitOfWorkFactory unitOfWork, IRuntimeLocks locks, SessionViews views)
    : ICommandHandler<MarkSessionReadCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(MarkSessionReadCommand command, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(command.SessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        if (session.ReviewedSequence == session.LastResponseSequence)
        {
            return await views.ToContractAsync(session, cancellationToken);
        }

        session.ReviewedSequence = session.LastResponseSequence;
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        var contract = await views.ToContractAsync(session, cancellationToken);
        work.Events.Publish(new AgentSessionChanged(session.Id, contract));
        await work.CommitAsync(cancellationToken);
        return contract;
    }
}
