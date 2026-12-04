using Laneforge.Contracts.Features.Radar.Models;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Radar.Exceptions;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneStashFile;

internal sealed class GetLaneStashFileQueryHandler(
    RadarLaneResolver laneResolver,
    LaneContentReader contentReader) : IQueryHandler<GetLaneStashFileQuery, LaneRevisionFileContract>
{
    private const int BaseParent = 0;
    private const int UntrackedParent = 2;

    public async ValueTask<LaneRevisionFileContract> Handle(GetLaneStashFileQuery query, CancellationToken cancellationToken)
    {
        var (repository, _, lane) = await laneResolver.ResolveAsync(query.RepositoryId, query.LaneId, false, cancellationToken);
        try
        {
            var parents = await contentReader.GetCommitParentsAsync(repository.Path, query.Sha, cancellationToken);
            if (parents is not { Count: >= 2 })
            {
                throw new LaneRevisionNotFoundException("Stash", query.Sha);
            }

            var parent = parents[BaseParent];
            var original = await contentReader.ReadFileAtCommitAsync(repository.Path, parent, query.Path, cancellationToken);
            var modified = await contentReader.ReadFileAtCommitAsync(repository.Path, query.Sha, query.Path, cancellationToken);
            if (modified is null && parents.Count > UntrackedParent)
            {
                modified = await contentReader.ReadFileAtCommitAsync(repository.Path, parents[UntrackedParent], query.Path, cancellationToken);
            }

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
