using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Core.Git.Models;
using Laneforge.Host.Features.LaneGit.Exceptions;
using Laneforge.Host.Features.LaneGit.Models;
using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.LaneGit.Services;

[ScopedService]
internal sealed class LaneGitService(
    ILaneforgeDatabase database,
    RadarLaneResolver laneResolver,
    ConflictRadarService radarService,
    IGitWorkspace workspace,
    IPathRules pathRules,
    LaneGitLocks locks)
{
    public async Task<LaneGitTarget> ResolveAsync(Guid repositoryId, string laneId, CancellationToken cancellationToken)
    {
        var (repository, _, lane) = await laneResolver.ResolveAsync(repositoryId, laneId, true, cancellationToken);
        if (lane.IsMainWorktree)
        {
            throw new LaneGitUnavailableException("The main checkout is read-only in Laneforge. Git actions work in lanes.");
        }

        if (lane.WorktreePath is not { } worktreePath || !Directory.Exists(worktreePath) || lane.Branch is not { } branch)
        {
            throw new LaneGitUnavailableException($"Lane '{lane.Name}' has no worktree on a branch.");
        }

        return new LaneGitTarget(repository, lane, worktreePath, branch);
    }

    public async Task<LaneGitStatusContract> GetStatusAsync(LaneGitTarget target, CancellationToken cancellationToken)
    {
        var status = await workspace.GetStatusAsync(target.WorktreePath, target.Repository.BaseBranch, cancellationToken);
        var blocker = await workspace.FindLocalMergeBlockerAsync(
            target.Repository.Path,
            target.Repository.BaseBranch,
            target.Branch,
            cancellationToken);
        return new LaneGitStatusContract(
            status.Branch,
            target.Repository.BaseBranch,
            status.AheadOfBase,
            status.BehindBase,
            status.Upstream,
            status.AheadOfUpstream,
            status.BehindUpstream,
            status.OriginUrl is not null,
            [.. status.UncommittedFiles.Select(file => new LaneGitFileContract(file.Path, file.ChangeKind.ToContract()))],
            status.Operation switch
            {
                GitOperationKind.Merge => LaneGitOperationContract.Merge,
                GitOperationKind.Rebase => LaneGitOperationContract.Rebase,
                _ => LaneGitOperationContract.None
            },
            status.ConflictedFiles,
            status.ConflictMarkersRemain,
            await IsAgentRunningAsync(target, cancellationToken),
            blocker,
            status.CommitSubjects);
    }

    public async Task<LaneGitResultContract> RunAsync(
        Guid repositoryId,
        string laneId,
        bool duringMerge,
        Func<LaneGitTarget, Task<GitOperationResult>> operation,
        CancellationToken cancellationToken)
    {
        var target = await ResolveAsync(repositoryId, laneId, cancellationToken);
        GitOperationResult result;
        using (await locks.AcquireAsync(target.WorktreePath, cancellationToken))
        {
            await EnsureIdleAsync(target, cancellationToken);
            if (!duringMerge)
            {
                var status = await workspace.GetStatusAsync(target.WorktreePath, target.Repository.BaseBranch, cancellationToken);
                if (status.Operation != GitOperationKind.None)
                {
                    throw new LaneMergeInProgressException(target.Lane.Name);
                }
            }

            result = await operation(target);
        }

        await radarService.RefreshAsync(target.Repository.ToRadarRepository(), cancellationToken);
        return new LaneGitResultContract(
            result.Outcome switch
            {
                GitOperationOutcome.Succeeded => LaneGitOutcomeContract.Succeeded,
                GitOperationOutcome.Conflict => LaneGitOutcomeContract.Conflict,
                _ => LaneGitOutcomeContract.Failed
            },
            result.Output,
            result.ConflictedFiles,
            result.ConflictsKept);
    }

    public async Task EnsureIdleAsync(LaneGitTarget target, CancellationToken cancellationToken)
    {
        if (await IsAgentRunningAsync(target, cancellationToken))
        {
            throw new LaneAgentRunningException(target.Lane.Name);
        }
    }

    private async Task<bool> IsAgentRunningAsync(LaneGitTarget target, CancellationToken cancellationToken)
    {
        var active = await database.AgentSessions
            .Where(session => session.Status == AgentSessionStatus.Running || session.Status == AgentSessionStatus.Starting)
            .ToListAsync(cancellationToken);
        var root = Path.GetFullPath(target.WorktreePath);
        return active.Any(session =>
            session.ArchivedAt is null
            && !string.IsNullOrWhiteSpace(session.Cwd)
            && pathRules.IsSameOrUnder(Path.GetFullPath(session.Cwd), root));
    }
}
