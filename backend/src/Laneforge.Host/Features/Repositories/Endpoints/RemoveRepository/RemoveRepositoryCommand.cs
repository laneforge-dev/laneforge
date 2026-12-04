namespace Laneforge.Host.Features.Repositories.Endpoints.RemoveRepository;

internal sealed record RemoveRepositoryCommand(Guid RepositoryId) : ICommand;
