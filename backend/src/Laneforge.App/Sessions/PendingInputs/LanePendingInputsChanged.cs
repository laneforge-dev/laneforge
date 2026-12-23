using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Sessions.PendingInputs;

internal sealed record LanePendingInputsChanged(Guid LaneId) : IEvent;
