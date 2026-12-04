namespace Laneforge.Contracts.Features.Radar.Models;

public sealed record OverlapContract(
    string Path,
    IReadOnlyList<OverlapLaneContract> Lanes,
    OverlapRiskContract Risk,
    string Summary);
