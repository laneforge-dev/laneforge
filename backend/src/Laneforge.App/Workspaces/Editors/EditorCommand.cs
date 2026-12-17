namespace Laneforge.App.Workspaces.Editors;

internal sealed record EditorCommand(string Executable, IReadOnlyList<string> Arguments);
