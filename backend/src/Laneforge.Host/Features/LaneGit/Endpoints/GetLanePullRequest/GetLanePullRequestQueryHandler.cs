using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;
using Laneforge.Host.Features.Radar.Extensions;

namespace Laneforge.Host.Features.LaneGit.Endpoints.GetLanePullRequest;

internal sealed class GetLanePullRequestQueryHandler(
    LaneGitService lanes,
    GitHubCli gitHub,
    ILaneforgeDatabase database,
    TimeProvider timeProvider)
    : IQueryHandler<GetLanePullRequestQuery, LanePullRequestStatusContract>
{
    public async ValueTask<LanePullRequestStatusContract> Handle(
        GetLanePullRequestQuery query,
        CancellationToken cancellationToken)
    {
        var target = await lanes.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var access = await gitHub.GetAccessAsync(target.WorktreePath, cancellationToken);
        if (!access.IsAvailable)
        {
            return new LanePullRequestStatusContract(access.Availability, access.Message, null);
        }

        var (pullRequest, error) = await gitHub.FindPullRequestAsync(
            access.Executable!,
            target.WorktreePath,
            target.Branch,
            cancellationToken);
        if (pullRequest is { State: PullRequestStateContract.Merged })
        {
            await database.MarkMergedAsync(target.Repository.Id, target.Branch, timeProvider.GetUtcNow(), cancellationToken);
        }

        return new LanePullRequestStatusContract(GitHubAvailabilityContract.Available, error, pullRequest);
    }
}
