using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Archive;

public sealed record ArchiveLaneCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneContract>;
