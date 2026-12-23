namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneNotFoundException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Lane not found", ErrorCodes.LaneNotFound, "This lane no longer exists.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
