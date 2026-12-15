namespace Laneforge.Contracts.Workspaces.Models;

public sealed record OverlapContract(
    string Path,
    IReadOnlyList<OverlapLaneContract> Lanes,
    OverlapRiskContract Risk,
    string Summary);
