using Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;
using Laneforge.Host.Features.Repositories.Extensions;

namespace Laneforge.Host.Features.Repositories.Endpoints.GetRepositories;

internal sealed class GetRepositoriesQueryHandler(ILaneforgeDatabase database)
    : IQueryHandler<GetRepositoriesQuery, IReadOnlyList<GetRepositoriesResponse>>
{
    public async ValueTask<IReadOnlyList<GetRepositoriesResponse>> Handle(
        GetRepositoriesQuery query,
        CancellationToken cancellationToken) =>
    [
        .. (await database.Repositories.OrderByName().ToListAsync(cancellationToken)).Select(repository => repository.ToGetRepositoriesResponse())
    ];
}
