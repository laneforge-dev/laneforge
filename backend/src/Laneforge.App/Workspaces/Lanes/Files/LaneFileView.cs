namespace Laneforge.App.Workspaces.Lanes.Files;

internal sealed record LaneFileView(string? Original, string? Modified, bool IsBinary, bool IsTooLarge);
