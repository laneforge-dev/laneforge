using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Update;

internal sealed class UpdateAgentTaskHandler(AgentTaskResolver resolver, TaskEditor editor) : ICommandHandler<UpdateAgentTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(UpdateAgentTaskCommand command, CancellationToken cancellationToken)
    {
        var context = await resolver.ResolveWithTaskAsync(command.Caller, cancellationToken);
        return await editor.EditAsync(context.Task!.Id, command.Revision, context.Session.Id, (_, task, _, _) =>
        {
            TaskEditor.RequireActive(task);
            if (command.Title is { } title)
            {
                task.Title = title.Trim();
            }

            if (command.Description is { } description)
            {
                task.Description = description;
            }

            return ValueTask.FromResult(true);
        }, cancellationToken);
    }
}
