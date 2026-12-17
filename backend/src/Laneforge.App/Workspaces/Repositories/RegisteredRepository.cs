using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Repositories;

internal sealed record RegisteredRepository(RepositoryRecord Repository, Guid MainLaneId, bool Added);
