using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.List;

internal sealed class GetLanesHandler(ILaneforgeStore store, LaneViews views) : IQueryHandler<GetLanesQuery, IReadOnlyList<LaneContract>>
{
    public async ValueTask<IReadOnlyList<LaneContract>> Handle(GetLanesQuery query, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var lanes = await store.Lanes.Active().ForRepositoryAsync(repository.Id, cancellationToken);
        return await views.ToContractsAsync(repository.Id, lanes, cancellationToken);
    }
}
