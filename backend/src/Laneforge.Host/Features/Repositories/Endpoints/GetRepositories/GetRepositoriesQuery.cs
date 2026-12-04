using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;

namespace Laneforge.Host.Features.Repositories.Endpoints.GetRepositories;

internal sealed record GetRepositoriesQuery : IQuery<IReadOnlyList<GetRepositoriesResponse>>;
