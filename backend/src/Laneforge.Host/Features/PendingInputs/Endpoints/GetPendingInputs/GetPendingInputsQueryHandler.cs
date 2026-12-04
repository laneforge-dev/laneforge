using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.GetPendingInputs;

internal sealed class GetPendingInputsQueryHandler(PendingInputService pendingInputs)
    : IQueryHandler<GetPendingInputsQuery, IReadOnlyList<PendingInputContract>>
{
    public async ValueTask<IReadOnlyList<PendingInputContract>> Handle(GetPendingInputsQuery query, CancellationToken cancellationToken) =>
        query.State == PendingInputStateContract.Resolved
            ? await pendingInputs.ListResolvedAsync(query.Limit, cancellationToken)
            : pendingInputs.ListOpen();
}
