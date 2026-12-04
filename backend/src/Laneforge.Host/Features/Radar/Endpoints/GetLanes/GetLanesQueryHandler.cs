using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLanes;

internal sealed class GetLanesQueryHandler(ILaneforgeDatabase database, ConflictRadarService radarService)
    : IQueryHandler<GetLanesQuery, IReadOnlyList<LaneContract>>
{
    public async ValueTask<IReadOnlyList<LaneContract>> Handle(GetLanesQuery query, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(query.RepositoryId, cancellationToken);
        return (await radarService.GetSnapshotAsync(repository.ToRadarRepository(), cancellationToken)).Lanes;
    }
}
