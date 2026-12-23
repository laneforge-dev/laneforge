using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Lanes.Files;

[ScopedService]
internal sealed class LaneFileTargets(ILaneforgeStore store, IGit git, RadarState radar)
{
    public async Task<LaneFileTarget> ResolveAsync(Guid repositoryId, Guid laneId, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(repositoryId, cancellationToken);
        var lane = await store.Lanes.GetActiveAsync(repositoryId, laneId, cancellationToken);
        var baseBranch = lane.BaseBranch ?? repository.BaseBranch;
        var snapshot = radar.Find(repository.Id);
        if (snapshot is not null && Find(snapshot, lane.Id) is { } radarLane)
        {
            return new LaneFileTarget(repository, lane, baseBranch, radarLane.BaseCommit ?? snapshot.BaseCommit, radarLane.Changes.HeadCommit, radarLane.Changes);
        }

        var repo = git.In(repository.Path);
        var baseCommit = await repo.RevParseAsync(baseBranch, cancellationToken)
                         ?? throw new LaneRevisionNotFoundException(baseBranch);
        var head = lane.Kind == LaneKind.Branch && lane.Branch is { } branch
            ? await repo.RevParseAsync(branch, cancellationToken) ?? throw new LaneRevisionNotFoundException(branch)
            : baseCommit;
        return new LaneFileTarget(repository, lane, baseBranch, baseCommit, head, null);
    }

    public async Task<string> MergeBaseAsync(LaneFileTarget target, CancellationToken cancellationToken)
    {
        var pair = new MergeBaseKey(target.HeadCommit, target.BaseCommit);
        if (radar.TryGetMergeBase(pair, out var cached))
        {
            return cached;
        }

        var mergeBase = await git.In(target.Repository.Path).MergeBaseAsync(target.BaseCommit, target.HeadCommit, cancellationToken) ?? "";
        radar.SetMergeBase(pair, mergeBase);
        return mergeBase;
    }

    private static RadarLane? Find(RadarSnapshot snapshot, Guid laneId)
    {
        foreach (var lane in snapshot.Lanes)
        {
            if (lane.Lane.Id == laneId)
            {
                return lane;
            }
        }

        return null;
    }
}
