using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.PendingInputs.Persistence;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.PendingInputs.List;

internal sealed class GetPendingInputsHandler(ILaneforgeStore store, PendingInputs inputs) : IQueryHandler<GetPendingInputsQuery, IReadOnlyList<PendingInputContract>>
{
    public async ValueTask<IReadOnlyList<PendingInputContract>> Handle(GetPendingInputsQuery query, CancellationToken cancellationToken)
    {
        if (query.State == PendingInputStateContract.Open)
        {
            var open = inputs.ListOpen(query.LaneId);
            var count = Math.Min(open.Count, query.Limit);
            var result = new PendingInputContract[count];
            for (var index = 0; index < count; index++)
            {
                result[index] = PendingInputMapper.ToContract(open[index]);
            }

            return result;
        }

        var resolved = await store.ResolvedPendingInputs.NewestResolvedAsync(query.LaneId, query.Limit, cancellationToken);
        var contracts = new PendingInputContract[resolved.Count];
        for (var index = 0; index < resolved.Count; index++)
        {
            contracts[index] = PendingInputMapper.ToContract(resolved[index]);
        }

        return contracts;
    }
}
