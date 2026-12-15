using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed record LaneWorld(RepositoryContract Repository, LaneContract Lane);
