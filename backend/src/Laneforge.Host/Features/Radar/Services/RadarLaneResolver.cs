using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Host.Features.Radar.Models;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService]
internal sealed class RadarLaneResolver(ILaneforgeDatabase database, ConflictRadarService radarService)
{
    public async Task<ResolvedRadarLane> ResolveAsync(
        Guid repositoryId,
        string laneId,
        bool refreshIfMissing,
        CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(repositoryId, cancellationToken);
        var radarRepository = repository.ToRadarRepository();
        var snapshot = await radarService.GetSnapshotAsync(radarRepository, cancellationToken);
        if (refreshIfMissing && snapshot.Error is null && !snapshot.HasLane(laneId))
        {
            snapshot = await radarService.RefreshAsync(radarRepository, cancellationToken);
        }

        if (snapshot.Error is { } radarError)
        {
            throw new RadarUnavailableException(radarError);
        }

        return new ResolvedRadarLane(repository, snapshot, snapshot.GetLane(laneId));
    }

    public async Task<ResolvedRadarLane> RefreshAsync(Guid repositoryId, string laneId, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(repositoryId, cancellationToken);
        var snapshot = await radarService.RefreshAsync(repository.ToRadarRepository(), cancellationToken);
        if (snapshot.Error is { } radarError)
        {
            throw new RadarUnavailableException(radarError);
        }

        return new ResolvedRadarLane(repository, snapshot, snapshot.GetLane(laneId));
    }
}
