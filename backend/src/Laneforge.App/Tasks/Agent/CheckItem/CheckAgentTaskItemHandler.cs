using Laneforge.App.Tasks.CheckItem;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.CheckItem;

internal sealed class CheckAgentTaskItemHandler(AgentTaskResolver resolver, TaskItemChecker checker) : ICommandHandler<CheckAgentTaskItemCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(CheckAgentTaskItemCommand command, CancellationToken cancellationToken)
    {
        var context = await resolver.ResolveWithTaskAsync(command.Caller, cancellationToken);
        return await checker.SetAsync(context.Task!.Id, command.Index, command.Checked, context.Session.Id, cancellationToken);
    }
}
