using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Unarchive;

public sealed record UnarchiveLaneCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneContract>;
