using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Models;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneFile;

internal sealed class GetLaneFileQueryHandler(
    RadarLaneResolver laneResolver,
    LaneContentReader contentReader) : IQueryHandler<GetLaneFileQuery, GetLaneFileResponse>
{
    public async ValueTask<GetLaneFileResponse> Handle(GetLaneFileQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var resolved = await laneResolver.ResolveAsync(query.RepositoryId, query.LaneId, false, cancellationToken);
            var response = await ReadAsync(resolved, query.Path, cancellationToken);
            if (response is not null)
            {
                return response;
            }

            var refreshed = await laneResolver.RefreshAsync(query.RepositoryId, query.LaneId, cancellationToken);
            return await ReadAsync(refreshed, query.Path, cancellationToken)
                   ?? throw new LaneFileNotFoundException(refreshed.Lane.Id, query.Path);
        }
        catch (GitCommandException exception)
        {
            throw new RadarUnavailableException(exception.Message);
        }
    }

    private async Task<GetLaneFileResponse?> ReadAsync(ResolvedRadarLane resolved, string path, CancellationToken cancellationToken)
    {
        var (repository, snapshot, lane) = resolved;
        var mergeBase = await contentReader.GetMergeBaseAsync(repository.Path, snapshot.BaseCommit, lane.HeadCommit, cancellationToken);
        var original = await contentReader.ReadFileAtCommitAsync(repository.Path, mergeBase, path, cancellationToken);
        var modified = lane.WorktreePath is { } worktreePath
            ? await contentReader.ReadWorktreeFileAsync(worktreePath, path, cancellationToken)
            : await contentReader.ReadFileAtCommitAsync(repository.Path, lane.HeadCommit, path, cancellationToken);

        if (original is null && modified is null)
        {
            return null;
        }

        var content = LaneFileContent.Classify(original, modified);
        return new GetLaneFileResponse(
            repository.Id,
            lane.Id,
            path,
            mergeBase,
            content.Original,
            content.Modified,
            content.IsBinary,
            content.IsTooLarge);
    }
}
