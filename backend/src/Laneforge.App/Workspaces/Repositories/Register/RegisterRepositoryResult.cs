using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Repositories.Register;

public sealed record RegisterRepositoryResult(RepositoryContract Repository, bool Added);
