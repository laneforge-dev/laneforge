using Laneforge.Contracts.Features.LaneGit.Models;
using Laneforge.Host.Features.LaneGit.Services;

namespace Laneforge.Host.Features.LaneGit.Endpoints.GetLaneGitStatus;

internal sealed class GetLaneGitStatusQueryHandler(LaneGitService lanes)
    : IQueryHandler<GetLaneGitStatusQuery, LaneGitStatusContract>
{
    public async ValueTask<LaneGitStatusContract> Handle(GetLaneGitStatusQuery query, CancellationToken cancellationToken)
    {
        var target = await lanes.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        return await lanes.GetStatusAsync(target, cancellationToken);
    }
}
