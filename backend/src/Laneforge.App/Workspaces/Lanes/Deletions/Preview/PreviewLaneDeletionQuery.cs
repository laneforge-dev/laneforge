using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Preview;

public sealed record PreviewLaneDeletionQuery(Guid RepositoryId, Guid LaneId) : IQuery<LaneDeletionPreviewContract>;
