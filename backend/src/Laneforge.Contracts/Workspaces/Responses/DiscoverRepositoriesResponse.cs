using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Responses;

public sealed record DiscoverRepositoriesResponse(
    string Path,
    int MaxDepth,
    IReadOnlyList<DiscoveredRepositoryContract> Repositories);
