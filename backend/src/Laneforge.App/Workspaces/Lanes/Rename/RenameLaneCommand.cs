using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Rename;

public sealed record RenameLaneCommand(Guid RepositoryId, Guid LaneId, string Name) : ICommand<LaneContract>;
