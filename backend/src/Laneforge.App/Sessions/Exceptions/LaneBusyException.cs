namespace Laneforge.App.Sessions.Exceptions;

public sealed class LaneBusyException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Lane busy", ErrorCodes.LaneBusy, "An agent is already running in this lane.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
