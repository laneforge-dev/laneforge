using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.List;

internal sealed class GetRepositoriesHandler(ILaneforgeStore store) : IQueryHandler<GetRepositoriesQuery, IReadOnlyList<RepositoryContract>>
{
    public async ValueTask<IReadOnlyList<RepositoryContract>> Handle(GetRepositoriesQuery query, CancellationToken cancellationToken)
    {
        var repositories = await store.Repositories.OrderedAsync(cancellationToken);
        var mainLanes = new Dictionary<Guid, Guid>();
        foreach (var lane in await store.Lanes.MainLanesAsync(cancellationToken))
        {
            mainLanes[lane.RepositoryId] = lane.Id;
        }

        var prefixes = await store.RepositoryTaskPrefixes.ByRepositoryAsync(cancellationToken);
        var result = new List<RepositoryContract>(repositories.Count);
        foreach (var repository in repositories)
        {
            result.Add(Mapper.Map(repository, mainLanes.GetValueOrDefault(repository.Id), prefixes.TryGetValue(repository.Id, out var own) ? own : []));
        }

        return result;
    }
}
