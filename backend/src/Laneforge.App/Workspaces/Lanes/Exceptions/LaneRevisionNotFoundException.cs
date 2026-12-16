namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneRevisionNotFoundException(string revision)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Revision not found", ErrorCodes.LaneRevisionNotFound, $"Revision '{revision}' was not found.")
{
    public string Revision { get; } = revision;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "revision", revision } };
}
