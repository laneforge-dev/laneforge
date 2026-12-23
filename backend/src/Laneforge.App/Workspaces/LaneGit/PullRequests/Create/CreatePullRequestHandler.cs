using Laneforge.App.Abstraction.Workspaces;
using Laneforge.App.Events;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.LaneGit.Exceptions;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Responses;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Create;

internal sealed class CreatePullRequestHandler(
    IGit git,
    IGitHub gitHub,
    LaneGitTargets targets,
    IRuntimeLocks locks,
    RadarSignals radar,
    EventDispatcher events,
    IPullRequestBodyAdditions bodyAdditions)
    : ICommandHandler<CreatePullRequestCommand, CreatePullRequestResponse>
{
    private const string Origin = "origin";
    private const string Head = "HEAD";

    public async ValueTask<CreatePullRequestResponse> Handle(CreatePullRequestCommand command, CancellationToken cancellationToken)
    {
        if (!command.Confirmed)
        {
            throw new PullRequestConfirmationRequiredException(command.LaneId);
        }

        var target = await targets.ResolveAsync(command.RepositoryId, command.LaneId, cancellationToken);
        var baseBranch = target.BaseBranch;
        using var lease = await locks.AcquireAsync(new RepositoryWriteLock(target.Repository.Id), cancellationToken);
        targets.EnsureIdle(target);
        var lane = git.In(target.WorktreePath);
        var status = await lane.StatusAsync(new GitStatusOptions(baseBranch) { IncludeCommitSubjects = false, IncludeOrigin = false }, cancellationToken);
        if (status.Uncommitted.Count > 0)
        {
            throw new PullRequestWorkingTreeDirtyException(target.Lane.Id);
        }

        if (!string.Equals(status.Branch, target.Branch, StringComparison.Ordinal) || string.Equals(target.Branch, baseBranch, StringComparison.Ordinal))
        {
            throw new PullRequestBranchInvalidException(target.Lane.Id);
        }

        var divergence = await lane.DivergenceAsync(baseBranch, Head, cancellationToken);
        if (divergence.Ahead < 1)
        {
            throw new PullRequestNoCommitsException(baseBranch);
        }

        var github = gitHub.In(target.WorktreePath);
        var access = await github.Auth.StatusAsync(cancellationToken);
        if (!access.IsAvailable)
        {
            throw new GitHubUnavailableException(access);
        }

        if (!await lane.Branch.ExistsOnRemoteAsync(Origin, baseBranch, cancellationToken))
        {
            throw new PullRequestBaseBranchUnavailableException(baseBranch);
        }

        var body = await bodyAdditions.CompleteAsync(target.Lane.Id, command.Body, cancellationToken);
        await lane.PushAsync(new GitPushRequest(Origin, [target.Branch]) { SetUpstream = true }, cancellationToken);
        var created = await github.Pr.CreateAsync(new GitHubPullRequestCreate(baseBranch, target.Branch, command.Title, body, command.Draft), cancellationToken);
        await events.DispatchAsync(new PullRequestOpened(target.Lane.Id), cancellationToken);
        radar.Bump(target.Lane.Id);
        radar.Request(target.Repository.Id);
        return new CreatePullRequestResponse(created.Url);
    }
}
