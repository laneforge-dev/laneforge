using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.LockKeys;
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
        if (pullRequest is not { State: GitHubPullRequestState.Open })
        {
            throw new GitHubPullRequestNotFoundException(pullRequest?.Number ?? 0);
        }

        await github.Pr.MergeAsync(pullRequest.Number, Mapper.Map(command.Method), cancellationToken);
        await using (var work = unitOfWork.Begin())
        {
            var lane = await work.Store.Lanes.GetAsync(target.Lane.Id, cancellationToken);
            lane.MergedAt ??= time.GetUtcNow();
            work.Store.Lanes.Update(lane);
            await work.CommitAsync(cancellationToken);
        }

        var output = LaneGitTexts.PullRequestMerged(pullRequest.Number);
        if (command.DeleteBranch)
        {
            await git.In(target.WorktreePath).PushDeleteAsync(Origin, target.Branch, cancellationToken);
            output = LaneGitTexts.PullRequestMergedBranchDeleted(pullRequest.Number, target.Branch);
        }

        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return LaneGitResults.Succeeded(output);
    }
}
