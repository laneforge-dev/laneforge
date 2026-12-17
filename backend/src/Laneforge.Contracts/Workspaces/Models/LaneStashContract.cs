namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneStashContract(
    string Reference,
    string Sha,
    string Message,
    DateTimeOffset CreatedAt,
    IReadOnlyList<HistoryFileContract> Files);
