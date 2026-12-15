using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Repositories.Mapping;

internal static class RepositoryMapper
{
    public static RepositoryContract ToContract(RepositoryRecord repository, Guid mainLaneId) =>
        new(repository.Id, repository.Name, repository.Path, repository.BaseBranch, mainLaneId, repository.RegisteredAt);
}
