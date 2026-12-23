using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.LaneGit.Exceptions;
using Laneforge.App.Workspaces.Lanes.Merged;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.GitHub;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Merge;

internal sealed class MergePullRequestHandler(
    IGit git,
    IGitHub gitHub,
    IUnitOfWorkFactory unitOfWork,
    LaneGitTargets targets,
    IRuntimeLocks locks,
    RadarSignals radar,
    TimeProvider time) : ICommandHandler<MergePullRequestCommand, LaneGitResultContract>
{
    private const string Origin = "origin";

    public async ValueTask<LaneGitResultContract> Handle(MergePullRequestCommand command, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(target.Repository.Id), cancellationToken);
        targets.EnsureIdle(target);
        var github = gitHub.In(target.WorktreePath);
        var access = await github.Auth.StatusAsync(cancellationToken);
        if (!access.IsAvailable)
        {
            throw new GitHubUnavailableException(access);
        }

        var pullRequest = await github.Pr.ViewForBranchAsync(target.Branch, cancellationToken);
        if (pullRequest is not { State: GitHubPullRequestState.Open or GitHubPullRequestState.Merged })
        {
            throw new GitHubPullRequestNotFoundException(pullRequest?.Number ?? 0);
        }

        if (pullRequest is { State: GitHubPullRequestState.Open, Checks: GitHubChecks.Failing })
        {
            throw new PullRequestChecksFailingException(pullRequest.Number);
        }

        if (pullRequest.State == GitHubPullRequestState.Open)
        {
            await github.Pr.MergeAsync(pullRequest.Number, Mapper.Map(command.Method), cancellationToken);
        }

        await using (var work = unitOfWork.Begin())
        {
            var lane = await work.Store.Lanes.GetAsync(target.Lane.Id, cancellationToken);
            if (lane.MergedAt is null)
            {
                lane.MergedAt = time.GetUtcNow();
                work.Events.Add(new LaneMerged(lane.Id));
            }

            work.Store.Lanes.Update(lane);
            await work.CommitAsync(cancellationToken);
        }

        var output = LaneGitTexts.PullRequestMerged(pullRequest.Number);
        if (command.DeleteBranch)
        {
            output = await DeleteRemoteBranchAsync(target, pullRequest.Number, cancellationToken);
        }

        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded(output);
    }

    private async Task<DisplayText> DeleteRemoteBranchAsync(LaneGitTarget target, int number, CancellationToken cancellationToken)
    {
        try
        {
            await git.In(target.WorktreePath).PushDeleteAsync(Origin, target.Branch, cancellationToken);
            return LaneGitTexts.PullRequestMergedBranchDeleted(number, target.Branch);
        }
        catch (LaneforgeException)
        {
            return LaneGitTexts.PullRequestMergedBranchNotDeleted(number, target.Branch);
        }
    }
}
