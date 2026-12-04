using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.DismissPendingInput;

internal sealed class DismissPendingInputCommandHandler(PendingInputService pendingInputs)
    : ICommandHandler<DismissPendingInputCommand, PendingInputContract>
{
    public ValueTask<PendingInputContract> Handle(DismissPendingInputCommand command, CancellationToken cancellationToken) =>
        ValueTask.FromResult(pendingInputs.Dismiss(command.PendingInputId));
}
