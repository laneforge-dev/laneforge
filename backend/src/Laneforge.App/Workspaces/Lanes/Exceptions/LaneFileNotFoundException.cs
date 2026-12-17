namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LaneFileNotFoundException(Guid laneId, string path)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "File not found", ErrorCodes.LaneFileNotFound, $"File '{path}' was not found in lane '{laneId}'.")
{
    public Guid LaneId { get; } = laneId;

    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId }, { "path", path } };
}
