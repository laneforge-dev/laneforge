using Laneforge.Contracts.Features.Repositories.Endpoints.DiscoverRepositories;

namespace Laneforge.Host.Features.Repositories.Endpoints.DiscoverRepositories;

internal sealed record DiscoverRepositoriesQuery(string Path) : IQuery<DiscoverRepositoriesResponse>;
