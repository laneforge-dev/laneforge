using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Radar.Get;

internal sealed class GetRadarHandler(ILaneforgeStore store, RadarState state, RadarRefresher refresher, TimeProvider time)
    : IQueryHandler<GetRadarQuery, RadarSnapshotContract>
{
    public async ValueTask<RadarSnapshotContract> Handle(GetRadarQuery query, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var snapshot = state.Find(repository.Id);
        if (snapshot is null)
        {
            await refresher.RefreshOrReportAsync(repository.Id, cancellationToken);
            snapshot = state.Find(repository.Id);
        }

        return snapshot is null
            ? Mapper.MapEmpty(repository.Id, repository.BaseBranch, time.GetUtcNow())
            : Mapper.Map(snapshot, time.GetUtcNow());
    }
}
