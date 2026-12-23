using Laneforge.App.Mappers;
using Laneforge.App.Tasks.Models;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Create;

internal sealed class CreateTaskHandler(TaskCreator creator) : ICommandHandler<CreateTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(CreateTaskCommand command, CancellationToken cancellationToken) =>
        await creator.CreateAsync(
            new TaskDraft(
                command.RepositoryId,
                command.Title!.Trim(),
                command.Description ?? "",
                command.Status is { } status ? Mapper.Map(status) : TaskItemStatus.Backlog,
                command.Priority is { } priority ? Mapper.Map(priority) : TaskPriority.None,
                command.Labels ?? [],
                null,
                Prefix: command.Prefix),
            cancellationToken);
}
