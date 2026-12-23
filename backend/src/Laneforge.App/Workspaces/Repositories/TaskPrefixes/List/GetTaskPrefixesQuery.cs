using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.List;

public sealed record GetTaskPrefixesQuery(Guid RepositoryId) : IQuery<IReadOnlyList<RepositoryTaskPrefixContract>>;
