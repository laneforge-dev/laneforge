using Laneforge.App.Jobs;
using Laneforge.App.Workspaces.Lanes.Merged;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction.GitHub;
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
            return new LanePullRequestStatusContract(PullRequestMapper.ToContract(access.Availability), access.Message, null);
        }

        var pullRequest = await github.Pr.ViewForBranchAsync(target.Branch, cancellationToken);
        if (pullRequest is { State: GitHubPullRequestState.Merged } && target.Lane.MergedAt is null)
        {
            observations.Add(new MergedLane(target.Lane.Id, time.GetUtcNow()));
            recorder.Request();
        }

        return new LanePullRequestStatusContract(
            GitHubAvailabilityContract.Available,
            null,
            pullRequest is null ? null : PullRequestMapper.ToContract(pullRequest));
    }
}
