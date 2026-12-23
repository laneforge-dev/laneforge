using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Initialize;

public sealed record InitializeRepositoryCommand(string Path) : ICommand<RepositoryContract>;
