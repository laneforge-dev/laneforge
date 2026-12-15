using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneStashFile;

internal sealed class GetLaneStashFileHandler(ILaneforgeStore store, LaneContentReader reader, IGit git)
    : IQueryHandler<GetLaneStashFileQuery, LaneRevisionFileContract>
{
    private const int BaseParent = 0;
    private const int UntrackedParent = 2;

    public async ValueTask<LaneRevisionFileContract> Handle(GetLaneStashFileQuery query, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var lane = await store.Lanes.GetActiveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var parents = await git.In(repository.Path).ParentsAsync(query.Sha, cancellationToken);
        if (parents is not { Count: >= 2 })
        {
            throw new LaneRevisionNotFoundException(query.Sha);
        }

        var parent = parents[BaseParent];
        var original = await reader.ReadCommitAsync(repository.Path, parent, query.Path, cancellationToken);
        var modified = await reader.ReadCommitAsync(repository.Path, query.Sha, query.Path, cancellationToken);
        if (modified is null && parents.Count > UntrackedParent)
        {
            modified = await reader.ReadCommitAsync(repository.Path, parents[UntrackedParent], query.Path, cancellationToken);
        }

        if (original is null && modified is null)
        {
            throw new LaneFileNotFoundException(lane.Id, query.Path);
        }

        var view = LaneFileContent.Classify(original, modified);
        return new LaneRevisionFileContract(repository.Id, lane.Id, query.Path, query.Sha, parent, view.Original, view.Modified, view.IsBinary, view.IsTooLarge);
    }
}
