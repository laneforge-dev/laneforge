using Laneforge.App.Mappers;
using Laneforge.App.Tasks.Models;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Create;

internal sealed class CreateAgentTaskHandler(AgentTaskResolver resolver, TaskCreator creator) : ICommandHandler<CreateAgentTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(CreateAgentTaskCommand command, CancellationToken cancellationToken)
    {
        var context = await resolver.ResolveAsync(command.Caller, cancellationToken);
        return await creator.CreateAsync(
            new TaskDraft(
                context.Session.RepositoryId,
                command.Title!.Trim(),
                command.Description ?? "",
                TaskItemStatus.Backlog,
                command.Priority is { } priority ? Mapper.Map(priority) : TaskPriority.None,
                command.Labels ?? [],
                context.Session.Id),
            cancellationToken);
    }
}
