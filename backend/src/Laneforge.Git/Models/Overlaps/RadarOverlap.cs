namespace Laneforge.Git.Models.Overlaps;

public sealed record RadarOverlap(string Path, IReadOnlyList<RadarOverlapLane> Lanes, RadarOverlapRisk Risk, DisplayText Summary);
