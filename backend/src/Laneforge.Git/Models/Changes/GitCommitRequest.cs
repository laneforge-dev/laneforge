namespace Laneforge.Git.Models.Changes;

public sealed record GitCommitRequest(string Message, IReadOnlyList<string> Paths);
