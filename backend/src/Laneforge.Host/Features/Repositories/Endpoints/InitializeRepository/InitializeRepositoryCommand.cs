using Laneforge.Host.Features.Repositories.Models;

namespace Laneforge.Host.Features.Repositories.Endpoints.InitializeRepository;

internal sealed record InitializeRepositoryCommand(string Path) : ICommand<RegisterRepositoryResult>;
