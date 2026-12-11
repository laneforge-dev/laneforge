using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Radar.Services;

[ScopedService]
internal sealed class LaneArchiveService(
    ILaneforgeDatabase database,
    RadarLaneResolver laneResolver,
    ConflictRadarService radarService,
    TimeProvider timeProvider)
{
    public async Task<LaneContract> SetArchivedAsync(
        Guid repositoryId,
        string laneId,
        bool archived,
        CancellationToken cancellationToken)
    {
        var resolved = await laneResolver.ResolveAsync(repositoryId, laneId, true, cancellationToken);
        var branch = resolved.Lane.Branch;
        var storedLanes = await database.Lanes.ForRepository(repositoryId).ToListAsync(cancellationToken);
        var stored = storedLanes.FirstOrDefault(candidate => candidate.Branch == branch)
                     ?? throw new LaneNotFoundException(repositoryId, laneId);

        database.Lanes.Update(stored with { ArchivedAt = archived ? timeProvider.GetUtcNow() : null });
        await database.SaveChangesAsync(cancellationToken);

        var snapshot = await radarService.RefreshAsync(resolved.Repository.ToRadarRepository(), cancellationToken);
        return snapshot.Lanes.First(candidate => candidate.Id == resolved.Lane.Id);
    }
}
