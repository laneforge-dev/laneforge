using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static RepositoryContract Map(RepositoryRecord repository, Guid mainLaneId) =>
        new(repository.Id, repository.Name, repository.Path, repository.BaseBranch, mainLaneId, repository.RegisteredAt);
}
