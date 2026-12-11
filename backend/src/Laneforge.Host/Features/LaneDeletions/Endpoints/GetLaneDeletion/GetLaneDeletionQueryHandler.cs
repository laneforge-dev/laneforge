using Laneforge.Contracts.Features.LaneDeletions.Models;
using Laneforge.Host.Features.LaneDeletions.Services;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.GetLaneDeletion;

internal sealed class GetLaneDeletionQueryHandler(LaneDeletionService deletions)
    : IQueryHandler<GetLaneDeletionQuery, LaneDeletionPreviewContract>
{
    public async ValueTask<LaneDeletionPreviewContract> Handle(GetLaneDeletionQuery query, CancellationToken cancellationToken) =>
        await deletions.PreviewAsync(query.RepositoryId, query.LaneId, cancellationToken);
}
