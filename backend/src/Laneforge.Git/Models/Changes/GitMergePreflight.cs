namespace Laneforge.Git.Models.Changes;

public sealed record GitMergePreflight(bool IsClean, string? TreeId, IReadOnlyList<string> ConflictedFiles);
