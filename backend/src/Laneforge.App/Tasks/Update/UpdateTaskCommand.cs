using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Update;

public sealed record UpdateTaskCommand(
    Guid TaskId,
    long Revision,
    string? Title,
    string? Description,
    TaskPriorityContract? Priority,
    IReadOnlyList<string>? Labels) : ICommand<TaskContract>;
