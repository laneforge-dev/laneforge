namespace Laneforge.Contracts.Features.Repositories.Endpoints.GetRepositories;

public sealed record GetRepositoriesResponse(
    Guid Id,
    string Name,
    string Path,
    string BaseBranch,
    DateTimeOffset RegisteredAt);
