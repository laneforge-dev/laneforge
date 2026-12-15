namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneCommitContract(
    string Sha,
    string Subject,
    string Author,
    DateTimeOffset CommittedAt,
    IReadOnlyList<HistoryFileContract> Files);
