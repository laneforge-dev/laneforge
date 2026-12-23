using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;

public sealed record AddTaskPrefixCommand(Guid RepositoryId, string? Prefix) : ICommand<RepositoryContract>
{
    public string Normalized => TaskPrefixRules.Normalize(Prefix);
}
