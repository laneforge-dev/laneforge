namespace Laneforge.App.Workspaces.Editors.Exceptions;

public sealed class EditorLaunchFailedException(string executable)
    : LaneforgeException(LaneforgeErrorKind.Failed, "Editor did not start", ErrorCodes.EditorLaunchFailed, $"Laneforge could not start '{executable}'. Check Settings → Tools → Editor.")
{
    public string Executable { get; } = executable;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "executable", executable } };
}
