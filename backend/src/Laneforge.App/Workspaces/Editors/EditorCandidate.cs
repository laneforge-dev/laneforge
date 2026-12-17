namespace Laneforge.App.Workspaces.Editors;

internal sealed record EditorCandidate(
    string Id,
    string Name,
    string Command,
    IReadOnlyList<string> MacBundles,
    IReadOnlyList<string> WindowsPaths,
    string? JetBrainsFolder = null);
