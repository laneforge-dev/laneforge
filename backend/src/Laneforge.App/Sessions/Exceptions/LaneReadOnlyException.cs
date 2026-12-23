namespace Laneforge.App.Sessions.Exceptions;

public sealed class LaneReadOnlyException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Lane read-only", ErrorCodes.LaneReadOnly, "Agents cannot run on the main checkout.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}
