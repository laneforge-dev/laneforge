using Laneforge.Contracts.Features.Radar.Models;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneCommitFile;

internal sealed class GetLaneCommitFileQueryHandler(
    RadarLaneResolver laneResolver,
    LaneContentReader contentReader) : IQueryHandler<GetLaneCommitFileQuery, LaneRevisionFileContract>
{
    public async ValueTask<LaneRevisionFileContract> Handle(GetLaneCommitFileQuery query, CancellationToken cancellationToken)
    {
        var (repository, _, lane) = await laneResolver.ResolveAsync(query.RepositoryId, query.LaneId, false, cancellationToken);
        try
        {
            var parents = await contentReader.GetCommitParentsAsync(repository.Path, query.Sha, cancellationToken)
                ?? throw new LaneRevisionNotFoundException("Commit", query.Sha);
            var parent = parents.Count > 0 ? parents[0] : null;
            var original = parent is null
                ? null
                : await contentReader.ReadFileAtCommitAsync(repository.Path, parent, query.Path, cancellationToken);
            var modified = await contentReader.ReadFileAtCommitAsync(repository.Path, query.Sha, query.Path, cancellationToken);

            if (original is null && modified is null)
            {
                throw new RevisionFileNotFoundException(query.Sha, query.Path);
            }

            var content = LaneFileContent.Classify(original, modified);
            return new LaneRevisionFileContract(
                repository.Id,
                lane.Id,
                query.Path,
                query.Sha,
                parent,
                content.Original,
                content.Modified,
                content.IsBinary,
                content.IsTooLarge);
        }
        catch (GitCommandException exception)
        {
            throw new RadarUnavailableException(exception.Message);
        }
    }
}
