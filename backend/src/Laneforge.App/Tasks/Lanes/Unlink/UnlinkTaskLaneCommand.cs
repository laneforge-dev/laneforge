using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Lanes.Unlink;

public sealed record UnlinkTaskLaneCommand(Guid TaskId, Guid LaneId) : ICommand<TaskContract>;
