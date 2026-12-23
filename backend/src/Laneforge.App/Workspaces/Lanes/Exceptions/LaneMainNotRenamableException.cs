namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneMainNotRenamableException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Main lane cannot be renamed", ErrorCodes.LaneMainNotRenamable, "The Main lane cannot be renamed.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
