using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Lanes.Link;

internal sealed class LinkTaskLaneHandler(TaskLaneLinker linker) : ICommandHandler<LinkTaskLaneCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(LinkTaskLaneCommand command, CancellationToken cancellationToken) =>
        await linker.LinkAsync(command.TaskId, command.LaneId, cancellationToken);
}
