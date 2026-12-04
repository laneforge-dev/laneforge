using Laneforge.Host.Features.Repositories.Models;

namespace Laneforge.Host.Features.Repositories.Endpoints.RegisterRepository;

internal sealed record RegisterRepositoryCommand(string Path, string? BaseBranch) : ICommand<RegisterRepositoryResult>;
