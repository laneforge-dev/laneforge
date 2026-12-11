using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile;
using Laneforge.Core.Abstraction.Git;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Models;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneFile;

internal sealed class GetLaneFileQueryHandler(
    RadarLaneResolver laneResolver,
    LaneContentReader contentReader,
    IGitRepositoryReader gitReader) : IQueryHandler<GetLaneFileQuery, GetLaneFileResponse>
{
    public async ValueTask<GetLaneFileResponse> Handle(GetLaneFileQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var resolved = await laneResolver.ResolveAsync(query.RepositoryId, query.LaneId, false, cancellationToken);
            var response = await ReadAsync(resolved, query.Path, query.UncommittedOnly, cancellationToken);
            if (response is not null)
            {
                return response;
            }

            var refreshed = await laneResolver.RefreshAsync(query.RepositoryId, query.LaneId, cancellationToken);
            return await ReadAsync(refreshed, query.Path, query.UncommittedOnly, cancellationToken)
                   ?? throw new LaneFileNotFoundException(refreshed.Lane.Id, query.Path);
        }
        catch (GitCommandException exception)
        {
            throw new RadarUnavailableException(exception.Message);
        }
    }

    private async Task<GetLaneFileResponse?> ReadAsync(
        ResolvedRadarLane resolved,
        string path,
        bool uncommittedOnly,
        CancellationToken cancellationToken)
    {
        var (repository, snapshot, lane) = resolved;
        var comparedCommit = uncommittedOnly
            ? await CurrentHeadAsync(repository.Path, lane, cancellationToken)
            : await contentReader.GetMergeBaseAsync(repository.Path, snapshot.BaseCommit, lane.HeadCommit, cancellationToken);
        var original = await contentReader.ReadFileAtCommitAsync(repository.Path, comparedCommit, path, cancellationToken);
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
            comparedCommit,
            content.Original,
            content.Modified,
            content.IsBinary,
            content.IsTooLarge);
    }

    private async Task<string> CurrentHeadAsync(string repositoryPath, LaneContract lane, CancellationToken cancellationToken) =>
        lane.Branch is { } branch
            ? await gitReader.FindBranchCommitAsync(repositoryPath, branch, cancellationToken) ?? lane.HeadCommit
            : lane.HeadCommit;
}
