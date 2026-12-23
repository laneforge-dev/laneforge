using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Workspaces.Lanes.Merged;

internal sealed record LaneMerged(Guid LaneId) : IEvent;
