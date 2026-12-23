using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneCommitFile;

internal sealed class GetLaneCommitFileHandler(ILaneforgeStore store, LaneContentReader reader, IGit git)
    : IQueryHandler<GetLaneCommitFileQuery, LaneRevisionFileContract>
{
    public async ValueTask<LaneRevisionFileContract> Handle(GetLaneCommitFileQuery query, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var lane = await store.Lanes.GetActiveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var parents = await git.In(repository.Path).ParentsAsync(query.Sha, cancellationToken)
                      ?? throw new LaneRevisionNotFoundException(query.Sha);
        var parent = parents.Count > 0 ? parents[0] : null;
        var original = parent is null ? null : await reader.ReadCommitAsync(repository.Path, parent, query.Path, cancellationToken);
        var modified = await reader.ReadCommitAsync(repository.Path, query.Sha, query.Path, cancellationToken);
        if (original is null && modified is null)
        {
            throw new LaneFileNotFoundException(lane.Id, query.Path);
        }

        var view = LaneFileContent.Classify(original, modified);
        return new LaneRevisionFileContract(repository.Id, lane.Id, query.Path, query.Sha, parent, view.Original, view.Modified, view.IsBinary, view.IsTooLarge);
    }
}
