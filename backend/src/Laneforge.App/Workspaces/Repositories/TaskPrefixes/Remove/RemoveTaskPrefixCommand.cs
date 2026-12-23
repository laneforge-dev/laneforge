using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.Remove;

public sealed record RemoveTaskPrefixCommand(Guid RepositoryId, string? Prefix) : ICommand<RepositoryContract>
{
    public string Normalized => TaskPrefixRules.Normalize(Prefix);
}
