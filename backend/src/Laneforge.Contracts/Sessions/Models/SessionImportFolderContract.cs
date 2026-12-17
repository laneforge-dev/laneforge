namespace Laneforge.Contracts.Sessions.Models;

public sealed record SessionImportFolderContract(
    string Path,
    SessionImportFolderStateContract State,
    Guid? RepositoryId,
    Guid? LaneId,
    string? RepositoryPath,
    IReadOnlyList<SessionImportCandidateContract> Sessions);
