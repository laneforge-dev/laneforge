using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Files.GetLaneStashFile;

public sealed record GetLaneStashFileQuery(Guid RepositoryId, Guid LaneId, string Sha, string Path) : IQuery<LaneRevisionFileContract>;
