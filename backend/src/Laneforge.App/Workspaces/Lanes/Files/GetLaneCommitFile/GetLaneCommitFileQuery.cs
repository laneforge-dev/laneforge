using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneCommitFile;

public sealed record GetLaneCommitFileQuery(Guid RepositoryId, Guid LaneId, string Sha, string Path) : IQuery<LaneRevisionFileContract>;
