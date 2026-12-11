using Laneforge.Core.Abstraction.FileSystem;
using Laneforge.Host.Features.LaneDeletions.Models;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.LaneDeletions.Services;

[ScopedService]
internal sealed class LaneRunResolver(ILaneforgeDatabase database, ConflictRadarService radarService, IPathRules pathRules)
{
    public const string MainLaneId = "main";
    private const string BranchPrefix = "branch:";
    private const string WorktreePrefix = "worktree:";

    public async Task<LaneDeletionTarget> ResolveAsync(Guid repositoryId, string laneId, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.GetRequiredAsync(repositoryId, cancellationToken);
        var lanes = await KnownLanesAsync(repository, false, cancellationToken);
        if (laneId != MainLaneId && lanes.All(candidate => candidate.Id != laneId))
        {
            lanes = await KnownLanesAsync(repository, true, cancellationToken);
        }

        var lane = lanes.FirstOrDefault(candidate => candidate.Id == laneId);
        var isMain = laneId == MainLaneId || lane is { IsMain: true };
        var (worktreePath, branch) = lane is { IsMain: false }
            ? (lane.WorktreePath, lane.Branch)
            : (null, null);
        if (lane is null && !isMain && !laneId.StartsWith(WorktreePrefix, StringComparison.Ordinal))
        {
            throw new LaneNotFoundException(repositoryId, laneId);
        }

        var targetId = isMain ? MainLaneId : laneId;
        var sessions = await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken);
        IReadOnlyList<AgentSession> runs =
        [
            .. sessions
                .Where(session => session.RepositoryId == repository.Id)
                .Where(session => LaneIdOf(session.Cwd, repository, lanes) == targetId)
                .OrderBy(session => session.CreatedAt)
        ];
        return new LaneDeletionTarget(repository, targetId, isMain, worktreePath, branch, runs);
    }

    private string LaneIdOf(string cwd, StoredRepository repository, IReadOnlyList<KnownLane> lanes)
    {
        var lane = lanes
            .Where(candidate => candidate.WorktreePath is not null && pathRules.IsSameOrUnder(cwd, candidate.WorktreePath))
            .OrderByDescending(candidate => candidate.WorktreePath!.Length)
            .FirstOrDefault();
        if (lane is { IsMain: false })
        {
            return lane.Id;
        }

        return lane is not null || pathRules.IsSameOrUnder(cwd, repository.Path) ? MainLaneId : WorktreePrefix + cwd;
    }

    private async Task<IReadOnlyList<KnownLane>> KnownLanesAsync(StoredRepository repository, bool refresh, CancellationToken cancellationToken)
    {
        var radarRepository = repository.ToRadarRepository();
        var snapshot = refresh
            ? await radarService.RefreshAsync(radarRepository, cancellationToken)
            : await radarService.GetSnapshotAsync(radarRepository, cancellationToken);
        List<KnownLane> lanes = snapshot.Error is null
            ? [.. snapshot.Lanes.Select(lane => new KnownLane(lane.Id, lane.WorktreePath, lane.Branch, lane.IsMainWorktree))]
            : [];
        var stored = await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken);
        lanes.AddRange(stored
            .Where(lane => lanes.All(known => known.Branch != lane.Branch))
            .Select(lane => new KnownLane(BranchPrefix + lane.Branch, lane.WorktreePath, lane.Branch, false)));
        return lanes;
    }

    private sealed record KnownLane(string Id, string? WorktreePath, string? Branch, bool IsMain);
}
