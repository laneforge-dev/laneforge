using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Lanes.Unlink;

internal sealed class UnlinkTaskLaneHandler(TaskLaneLinker linker) : ICommandHandler<UnlinkTaskLaneCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(UnlinkTaskLaneCommand command, CancellationToken cancellationToken) =>
        await linker.UnlinkAsync(command.TaskId, command.LaneId, cancellationToken);
}
