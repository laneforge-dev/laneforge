namespace Laneforge.App.Sessions.Exceptions;

public sealed class LaneReadOnlyException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Lane read-only", ErrorCodes.LaneReadOnly, $"Lane '{laneId}' is the main lane and does not run managed agents.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
