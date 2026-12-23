using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.App.Workspaces.LaneGit.Exceptions;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.LaneGit;

[ScopedService]
internal sealed class LaneGitTargets(ILaneforgeStore store, LiveSessions liveSessions)
{
    public async Task<LaneGitTarget> ResolveAsync(Guid repositoryId, Guid laneId, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(repositoryId, cancellationToken);
        var lane = await store.Lanes.GetActiveAsync(repositoryId, laneId, cancellationToken);
        if (lane.Kind != LaneKind.Branch || lane.WorktreePath is null || lane.Branch is null || !Directory.Exists(lane.WorktreePath))
        {
            throw new LaneGitUnavailableException(lane.Id);
        }

        return new LaneGitTarget(repository, lane, lane.WorktreePath, lane.Branch, lane.BaseBranch ?? repository.BaseBranch);
    }

    public void EnsureIdle(LaneGitTarget target)
    {
        if (liveSessions.IsLaneBusy(target.Lane.Id))
        {
            throw new LaneAgentRunningException(target.Lane.Id);
        }
    }
}
