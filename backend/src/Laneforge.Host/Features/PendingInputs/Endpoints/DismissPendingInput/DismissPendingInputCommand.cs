using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.DismissPendingInput;

internal sealed record DismissPendingInputCommand(Guid PendingInputId) : ICommand<PendingInputContract>;
