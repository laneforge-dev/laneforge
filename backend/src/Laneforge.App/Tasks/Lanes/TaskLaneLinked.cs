using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Tasks.Lanes;

internal sealed record TaskLaneLinked(Guid TaskId, Guid LaneId) : IEvent;
