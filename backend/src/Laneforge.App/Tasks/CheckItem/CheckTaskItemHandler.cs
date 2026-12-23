using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.CheckItem;

internal sealed class CheckTaskItemHandler(TaskItemChecker checker) : ICommandHandler<CheckTaskItemCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(CheckTaskItemCommand command, CancellationToken cancellationToken) =>
        await checker.SetAsync(command.TaskId, command.Index, command.Checked, null, cancellationToken);
}
