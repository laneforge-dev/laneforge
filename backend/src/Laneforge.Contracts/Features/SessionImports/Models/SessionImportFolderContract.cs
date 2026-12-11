namespace Laneforge.Contracts.Features.SessionImports.Models;

public sealed record SessionImportFolderContract(
    string Path,
    SessionImportFolderStateContract State,
    Guid? RepositoryId,
    string? RepositoryPath,
    IReadOnlyList<SessionImportCandidateContract> Sessions);
