using Laneforge.Contracts.Features.LaneDeletions.Models;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.GetLaneDeletion;

internal sealed record GetLaneDeletionQuery(Guid RepositoryId, string LaneId) : IQuery<LaneDeletionPreviewContract>;
