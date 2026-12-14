namespace Laneforge.Contracts.Workspaces.Models;

[EnumText]
public enum LaneKind
{
    [Text("branch")] Branch,
    [Text("main")] Main,
    [Text("output")] Output
}
