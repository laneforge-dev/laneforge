namespace Laneforge.Contracts.Workspaces.Models;

public sealed record RepositoryContract(Guid Id, string Name, string Path, string BaseBranch, Guid MainLaneId, DateTimeOffset RegisteredAt, string? TaskPrefix, IReadOnlyList<string> TaskPrefixes);
