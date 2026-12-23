using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Lanes.Link;

public sealed record LinkTaskLaneCommand(Guid TaskId, Guid LaneId) : ICommand<TaskContract>;
