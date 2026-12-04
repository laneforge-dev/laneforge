using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.GetPendingInputs;

internal sealed record GetPendingInputsQuery(PendingInputStateContract State, int Limit)
    : IQuery<IReadOnlyList<PendingInputContract>>;
