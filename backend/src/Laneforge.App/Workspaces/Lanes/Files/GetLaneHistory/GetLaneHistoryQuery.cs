using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneHistory;

public sealed record GetLaneHistoryQuery(Guid RepositoryId, Guid LaneId) : IQuery<GetLaneHistoryResponse>;
