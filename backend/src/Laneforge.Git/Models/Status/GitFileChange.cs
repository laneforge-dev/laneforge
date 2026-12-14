namespace Laneforge.Git.Models.Status;

public sealed record GitFileChange(string Path, GitChangeKind Kind);
