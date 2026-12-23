using Laneforge.App.Jobs;
using Laneforge.App.Mappers;
using Laneforge.App.Workspaces.Lanes.Merged;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.GitHub;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Get;

internal sealed class GetLanePullRequestHandler(
    IGitHub gitHub,
    LaneGitTargets targets,
    LaneMergeObservations observations,
    JobTrigger<LaneMergeRecorder> recorder,
    TimeProvider time) : IQueryHandler<GetLanePullRequestQuery, LanePullRequestStatusContract>
{
    public async ValueTask<LanePullRequestStatusContract> Handle(GetLanePullRequestQuery query, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var github = gitHub.In(target.WorktreePath);
        var access = await github.Auth.StatusAsync(cancellationToken);
        if (!access.IsAvailable)
        {
            return Unavailable(access);
        }

        GitHubPullRequest? pullRequest;
        try
        {
            pullRequest = await github.Pr.ViewForBranchAsync(target.Branch, cancellationToken);
        }
        catch (GitHubUnavailableException exception)
        {
            return Unavailable(exception.Access);
        }

        if (pullRequest is { State: GitHubPullRequestState.Merged } && target.Lane.MergedAt is null)
        {
            observations.Add(new MergedLane(target.Lane.Id, time.GetUtcNow()));
            recorder.Request();
        }

        return new LanePullRequestStatusContract(
            GitHubAvailabilityContract.Available,
            null,
            pullRequest is null ? null : Mapper.Map(pullRequest));
    }

    private static LanePullRequestStatusContract Unavailable(GitHubAccess access) =>
        new(Mapper.Map(access.Availability), access.Message, null);
}
