using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Sessions.PendingInputs;

internal sealed class PendingInputWaiterSignal(PendingInputs inputs) : IEventHandler<PendingInputResolved>
{
    public ValueTask HandleAsync(PendingInputResolved resolved, CancellationToken cancellationToken)
    {
        inputs.Signal(resolved.Id, resolved.Answer);
        return ValueTask.CompletedTask;
    }
}
