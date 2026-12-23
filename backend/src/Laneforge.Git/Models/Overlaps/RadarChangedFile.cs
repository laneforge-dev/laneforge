namespace Laneforge.Git.Models.Overlaps;

public sealed record RadarChangedFile(string Path, GitChangeKind Kind, bool Committed, bool Uncommitted, int Additions, int Deletions);
