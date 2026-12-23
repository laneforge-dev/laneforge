using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Create;

public sealed record CreateTaskCommand(
    Guid RepositoryId,
    string? Title,
    string? Description,
    TaskStatusContract? Status,
    TaskPriorityContract? Priority,
    IReadOnlyList<string>? Labels,
    string? Prefix = null) : ICommand<TaskContract>;
