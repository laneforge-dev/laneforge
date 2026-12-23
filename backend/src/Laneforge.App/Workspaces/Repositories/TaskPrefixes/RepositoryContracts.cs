using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes;

internal static class RepositoryContracts
{
    public static async Task<RepositoryContract> ToContractAsync(this ILaneforgeStore store, RepositoryRecord repository, IReadOnlyList<RepositoryTaskPrefixRecord> prefixes, CancellationToken cancellationToken)
    {
        var main = await store.Lanes.GetMainAsync(repository.Id, cancellationToken);
        var ordered = new List<RepositoryTaskPrefixRecord>(prefixes);
        ordered.Sort(static (left, right) => left.Position.CompareTo(right.Position));
        return Mapper.Map(repository, main.Id, ordered);
    }
}
