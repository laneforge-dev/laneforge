using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Live.Messages;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Live.CancelQueuedMessage;

internal sealed class CancelQueuedMessageHandler(IUnitOfWorkFactory unitOfWork, LiveMessageQueue queue, SessionViews views)
    : ICommandHandler<CancelQueuedMessageCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(CancelQueuedMessageCommand command, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        await queue.CancelAsync(work, session, command.MessageId, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return await views.ToContractAsync(session, cancellationToken);
    }
}
