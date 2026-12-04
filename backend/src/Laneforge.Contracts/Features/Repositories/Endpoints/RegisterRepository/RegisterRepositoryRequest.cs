namespace Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

public sealed record RegisterRepositoryRequest(string Path, string? BaseBranch = null);
