using Laneforge.Contracts.Features.Repositories.Models;

namespace Laneforge.Contracts.Features.Repositories.Endpoints.DiscoverRepositories;

public sealed record DiscoverRepositoriesResponse(
    string Path,
    int MaxDepth,
    IReadOnlyList<DiscoveredRepositoryContract> Repositories);
