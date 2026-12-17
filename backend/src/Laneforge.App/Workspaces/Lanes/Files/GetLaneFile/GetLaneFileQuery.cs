using Laneforge.Contracts.Workspaces.Responses;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneFile;

public sealed record GetLaneFileQuery(Guid RepositoryId, Guid LaneId, string Path, bool UncommittedOnly) : IQuery<GetLaneFileResponse>;
