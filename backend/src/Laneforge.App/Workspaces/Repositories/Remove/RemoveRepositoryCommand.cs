using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Remove;

public sealed record RemoveRepositoryCommand(Guid RepositoryId) : ICommand;
