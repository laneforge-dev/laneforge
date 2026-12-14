namespace Laneforge.Git.Models.Overlaps;

public sealed record RadarOverlapLane(string Key, GitChangeKind Kind, bool Committed, bool Uncommitted);
