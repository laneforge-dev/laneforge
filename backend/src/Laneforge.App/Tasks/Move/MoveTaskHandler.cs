using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Move;

internal sealed class MoveTaskHandler(TaskEditor editor, TaskRanking ranking) : ICommandHandler<MoveTaskCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(MoveTaskCommand command, CancellationToken cancellationToken) =>
        await editor.EditAsync(command.TaskId, command.Revision, null, async (work, task, now, token) =>
        {
            TaskEditor.RequireActive(task);
            var status = Mapper.Map(command.Status);
            var after = await NeighbourAsync(work, command.AfterTaskId, status, token);
            var before = await NeighbourAsync(work, command.BeforeTaskId, status, token);
            if (task.Status != status)
            {
                task.Status = status;
                task.StatusChangedAt = now;
            }

            task.Rank = after is null && before is null && command.AfterTaskId is not null && command.BeforeTaskId is null
                ? await ranking.BottomAsync(status, task.Id, token)
                : await ranking.BetweenAsync(status, task.Id, after, before, token);
            return true;
        }, cancellationToken);

    private static async Task<TaskItemRecord?> NeighbourAsync(IUnitOfWork work, Guid? taskId, TaskItemStatus status, CancellationToken cancellationToken)
    {
        if (taskId is not { } id)
        {
            return null;
        }

        var neighbour = await work.Store.Tasks.FirstOrDefaultAsync(task => task.Id == id, cancellationToken);
        return neighbour is { ArchivedAt: null, DeletedAt: null } && neighbour.Status == status ? neighbour : null;
    }
}
