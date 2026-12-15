using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Lanes.Mapping;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Status;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Status;

internal sealed class GetLaneGitStatusHandler(LaneGitTargets targets, IGit git, LiveSessions liveSessions)
    : IQueryHandler<GetLaneGitStatusQuery, LaneGitStatusContract>
{
    public async ValueTask<LaneGitStatusContract> Handle(GetLaneGitStatusQuery query, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var baseBranch = target.Repository.BaseBranch;
        var status = await git.In(target.WorktreePath).StatusAsync(new GitStatusOptions(baseBranch), cancellationToken);
        var localMerge = await git.In(target.Repository.Path).CheckLocalMergeAsync(baseBranch, target.Branch, cancellationToken);
        var files = new LaneGitFileContract[status.Uncommitted.Count];
        for (var index = 0; index < files.Length; index++)
        {
            files[index] = new LaneGitFileContract(status.Uncommitted[index].Path, LaneMapper.ToContract(status.Uncommitted[index].Kind));
        }

        return new LaneGitStatusContract(
            status.Branch,
            baseBranch,
            status.Base?.Ahead ?? 0,
            status.Base?.Behind ?? 0,
            status.Upstream?.Name,
            status.Upstream?.Divergence.Ahead ?? 0,
            status.Upstream?.Divergence.Behind ?? 0,
            status.OriginUrl is not null,
            files,
            status.Operation switch
            {
                GitOperationKind.Merge => LaneGitOperationContract.Merge,
                GitOperationKind.Rebase => LaneGitOperationContract.Rebase,
                _ => LaneGitOperationContract.None
            },
            status.ConflictedFiles,
            status.ConflictMarkersRemain,
            liveSessions.IsLaneBusy(target.Lane.Id),
            LocalMergeBlockers.Describe(localMerge.Blocker, baseBranch),
            status.CommitSubjects);
    }
}
