namespace Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

public sealed record RegisterRepositoryResponse(
    Guid Id,
    string Name,
    string Path,
    string BaseBranch,
    DateTimeOffset RegisteredAt);
