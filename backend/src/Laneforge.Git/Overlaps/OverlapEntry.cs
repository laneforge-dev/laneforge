namespace Laneforge.Git.Overlaps;

internal readonly record struct OverlapEntry(RadarLaneChanges Lane, RadarChangedFile File, GitFileDiff? Diff);
