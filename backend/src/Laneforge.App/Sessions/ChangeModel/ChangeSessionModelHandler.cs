using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Settings;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.ChangeModel;

internal sealed class ChangeSessionModelHandler(
    IUnitOfWorkFactory unitOfWork,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    LastUsedAgent lastUsed,
    SessionViews views) : ICommandHandler<ChangeSessionModelCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(ChangeSessionModelCommand command, CancellationToken cancellationToken)
    {
        using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(command.SessionId), cancellationToken);
        var model = command.Model is { Length: > 0 } value ? value.Trim() : null;
        AgentSessionContract contract;
        AgentId agent;
        using (await locks.AcquireAsync(new SessionWriteLock(command.SessionId), cancellationToken))
        {
            await using var work = unitOfWork.Begin();
            var session = await work.Store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
            if (session.Kind != AgentSessionKindContract.Managed)
            {
                throw new SessionNotManagedException(session.Id);
            }

            if (session.Model == model && session.Effort == command.Effort)
            {
                return await views.ToContractAsync(session, cancellationToken);
            }

            session.Model = model;
            session.Effort = command.Effort;
            session.Revision++;
            work.Store.AgentSessions.Update(session);
            contract = await views.ToContractAsync(session, cancellationToken);
            work.Events.Publish(new AgentSessionChanged(session.Id, contract));
            await work.CommitAsync(cancellationToken);
            agent = session.AgentId;
        }

        await lastUsed.RecordAsync(agent, model, command.Effort, cancellationToken);

        if (liveSessions.Find(command.SessionId) is { IsEnding: false } live)
        {
            await live.ApplyModelAsync(model, command.Effort, cancellationToken);
        }

        return contract;
    }
}
