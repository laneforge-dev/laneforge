using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneDiff;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneDiff;

internal sealed class GetLaneDiffQueryHandler(
    RadarLaneResolver laneResolver,
    LaneContentReader contentReader) : IQueryHandler<GetLaneDiffQuery, GetLaneDiffResponse>
{
    public async ValueTask<GetLaneDiffResponse> Handle(GetLaneDiffQuery query, CancellationToken cancellationToken)
    {
        var (repository, snapshot, lane) = await laneResolver.ResolveAsync(query.RepositoryId, query.LaneId, true, cancellationToken);

        try
        {
            var mergeBase = await contentReader.GetMergeBaseAsync(repository.Path, snapshot.BaseCommit, lane.HeadCommit, cancellationToken);

            return new GetLaneDiffResponse(
                repository.Id,
                lane.Id,
                snapshot.BaseBranch,
                mergeBase,
                lane.HeadCommit,
                lane.ChangedFiles);
        }
        catch (GitCommandException exception)
        {
            throw new RadarUnavailableException(exception.Message);
        }
    }
}
