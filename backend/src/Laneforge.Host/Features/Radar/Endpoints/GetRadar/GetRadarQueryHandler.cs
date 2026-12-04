using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Endpoints.GetRadar;

internal sealed class GetRadarQueryHandler(ILaneforgeDatabase database, ConflictRadarService radarService)
    : IQueryHandler<GetRadarQuery, RadarSnapshotContract>
{
    public async ValueTask<RadarSnapshotContract> Handle(GetRadarQuery query, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(query.RepositoryId, cancellationToken);
        return await radarService.GetSnapshotAsync(repository.ToRadarRepository(), cancellationToken);
    }
}
