namespace Laneforge.Contracts.Features.Radar.Models;

public sealed record LaneStashContract(
    string Reference,
    string Sha,
    string Message,
    DateTimeOffset CreatedAt,
    IReadOnlyList<HistoryFileContract> Files);
