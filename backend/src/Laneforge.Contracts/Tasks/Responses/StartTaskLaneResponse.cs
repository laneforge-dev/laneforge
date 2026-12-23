using Laneforge.Contracts.Common;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Tasks.Responses;

public sealed record StartTaskLaneResponse(TaskContract Task, Guid LaneId, Guid? SessionId, DisplayTextContract? SessionError, IReadOnlyList<TaskContract> Tasks);
