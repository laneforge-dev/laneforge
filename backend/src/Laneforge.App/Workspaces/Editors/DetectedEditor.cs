namespace Laneforge.App.Workspaces.Editors;

internal sealed record DetectedEditor(string Id, string Name, string Executable, IReadOnlyList<string> Arguments);
