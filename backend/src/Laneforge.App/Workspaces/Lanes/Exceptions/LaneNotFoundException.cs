namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneNotFoundException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Lane not found", ErrorCodes.LaneNotFound, $"Lane '{laneId}' was not found.")
{
    public Guid LaneId { get; } = laneId;
}
