using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

internal readonly record struct RadarLaneRead(RadarLaneChanges Changes, DisplayText? Error);
