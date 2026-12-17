namespace Laneforge.App.Workspaces.Editors.Exceptions;

public sealed class EditorUnavailableException()
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "No editor found", ErrorCodes.EditorUnavailable, "Laneforge found no editor. Choose one in Settings → Tools → Editor.");
