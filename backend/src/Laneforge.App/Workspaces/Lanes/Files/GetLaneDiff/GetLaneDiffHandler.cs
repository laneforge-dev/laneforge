using Laneforge.App.Workspaces.Lanes.Mapping;
using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneDiff;

internal sealed class GetLaneDiffHandler(LaneFileTargets targets) : IQueryHandler<GetLaneDiffQuery, GetLaneDiffResponse>
{
    public async ValueTask<GetLaneDiffResponse> Handle(GetLaneDiffQuery query, CancellationToken cancellationToken)
    {
        var target = await targets.ResolveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var mergeBase = await targets.MergeBaseAsync(target, cancellationToken);
        return new GetLaneDiffResponse(
            target.Repository.Id,
            target.Lane.Id,
            target.Repository.BaseBranch,
            mergeBase,
            target.HeadCommit,
            target.Changes is null ? [] : LaneMapper.ToContracts(target.Changes.Files));
    }
}
