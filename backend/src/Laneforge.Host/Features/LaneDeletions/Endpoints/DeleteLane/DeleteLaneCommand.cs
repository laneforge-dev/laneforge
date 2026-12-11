using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;
using Laneforge.Contracts.Features.LaneDeletions.Models;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.DeleteLane;

internal sealed record DeleteLaneCommand(Guid RepositoryId, string LaneId, DeleteLaneRequest Request) : ICommand<LaneDeletionResultContract>;
