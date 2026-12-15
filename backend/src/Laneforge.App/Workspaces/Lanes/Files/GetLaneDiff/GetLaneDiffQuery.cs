using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneDiff;

public sealed record GetLaneDiffQuery(Guid RepositoryId, Guid LaneId) : IQuery<GetLaneDiffResponse>;
