namespace Laneforge.App.Sessions.Exceptions;

public sealed class LaneBusyException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Lane busy", ErrorCodes.LaneBusy, $"Lane '{laneId}' already has a live agent run.")
{
    public Guid LaneId { get; } = laneId;
}
