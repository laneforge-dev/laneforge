using Laneforge.Contracts.Features.Repositories.Endpoints.RegisterRepository;

namespace Laneforge.Host.Features.Repositories.Models;

internal sealed record RegisterRepositoryResult(RegisterRepositoryResponse Repository, bool Added);
