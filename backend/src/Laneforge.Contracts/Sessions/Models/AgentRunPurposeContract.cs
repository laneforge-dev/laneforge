namespace Laneforge.Contracts.Sessions.Models;

[EnumText]
public enum AgentRunPurposeContract
{
    [Text("update-from-base")] UpdateFromBase,
    [Text("resolve-conflicts")] ResolveConflicts,
    [Text("check-overlaps")] CheckOverlaps
}
