using Laneforge.Agents.Models.PendingInputs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.PendingInputs.Persistence;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.PendingInputs.Dismiss;

internal sealed class DismissPendingInputHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    PendingInputCoordinator pendingInputs,
    TimeProvider time) : ICommandHandler<DismissPendingInputCommand, PendingInputContract>
{
    public async ValueTask<PendingInputContract> Handle(DismissPendingInputCommand command, CancellationToken cancellationToken)
    {
        var entry = pendingInputs.Find(command.PendingInputId);
        if (entry is null)
        {
            throw await store.ResolvedPendingInputs.ContainsAsync(command.PendingInputId, cancellationToken)
                ? new PendingInputResolvedException(command.PendingInputId)
                : new PendingInputNotFoundException(command.PendingInputId);
        }

        if (entry.Request.Kind != PendingInputKind.Elicitation)
        {
            throw new PendingInputNotDismissableException(entry.Id);
        }

        await using var work = unitOfWork.Begin();
        if (!pendingInputs.Resolve(work, entry.Id, PendingInputStatusContract.Dismissed, null))
        {
            throw new PendingInputResolvedException(entry.Id);
        }

        await work.CommitAsync(cancellationToken);
        return PendingInputMapper.ToContract(PendingInputMapper.ToResolved(entry, PendingInputStatusContract.Dismissed, null, time.GetUtcNow()));
    }
}
