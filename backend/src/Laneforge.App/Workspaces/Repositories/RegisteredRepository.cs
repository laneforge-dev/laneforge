using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Repositories;

internal sealed record RegisteredRepository(RepositoryRecord Repository, RepositoryContract Contract, bool Added);
