using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Register;

public sealed record RegisterRepositoryCommand(string Path, string? BaseBranch) : ICommand<RegisterRepositoryResult>;
