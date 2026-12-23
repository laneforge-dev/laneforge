using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.List;

public sealed record GetRepositoriesQuery : IQuery<IReadOnlyList<RepositoryContract>>;
