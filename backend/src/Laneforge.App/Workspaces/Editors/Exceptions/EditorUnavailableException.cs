namespace Laneforge.App.Workspaces.Editors.Exceptions;

public sealed class EditorUnavailableException(string detail)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "No editor found", ErrorCodes.EditorUnavailable, detail)
{
    public string Detail { get; } = detail;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { ErrorValues.Detail, detail } };
}
