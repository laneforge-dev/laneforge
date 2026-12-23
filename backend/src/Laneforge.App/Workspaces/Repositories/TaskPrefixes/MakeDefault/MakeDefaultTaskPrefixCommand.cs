using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.MakeDefault;

public sealed record MakeDefaultTaskPrefixCommand(Guid RepositoryId, string? Prefix) : ICommand<RepositoryContract>
{
    public string Normalized => TaskPrefixRules.Normalize(Prefix);
}
