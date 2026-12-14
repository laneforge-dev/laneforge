namespace Laneforge.Git.Models.History;

public sealed record GitFileDiff(string Path, int Additions, int Deletions, IReadOnlyList<GitLineRange> Hunks, bool IsBinary);
