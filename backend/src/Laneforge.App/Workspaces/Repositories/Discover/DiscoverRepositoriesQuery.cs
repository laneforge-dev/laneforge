using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Discover;

public sealed record DiscoverRepositoriesQuery(string Path) : IQuery<DiscoverRepositoriesResponse>;
