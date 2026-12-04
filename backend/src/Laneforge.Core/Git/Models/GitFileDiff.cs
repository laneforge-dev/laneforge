namespace Laneforge.Core.Git.Models;

internal sealed record GitFileDiff(
    string Path,
    int Additions,
    int Deletions,
    IReadOnlyList<GitLineRange> Hunks,
    bool IsBinary);
