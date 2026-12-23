using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.Link;

internal sealed class LinkTaskIssueHandler(ILaneforgeStore store, TaskIssueSource issues, TaskEditor editor)
    : ICommandHandler<LinkTaskIssueCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(LinkTaskIssueCommand command, CancellationToken cancellationToken)
    {
        var current = await store.Tasks.GetAsync(command.TaskId, cancellationToken);
        TaskEditor.RequireActive(current);
        var repository = await issues.RepositoryAsync(current.RepositoryId, cancellationToken);
        var issue = await issues.GetAsync(repository, command.Number, cancellationToken);
        return await editor.EditAsync(command.TaskId, null, null, async (work, task, _, token) =>
        {
            TaskEditor.RequireActive(task);
            var other = await work.Store.Tasks.FirstOrDefaultAsync(row => row.RepositoryId == task.RepositoryId && row.IssueNodeId == issue.NodeId, token);
            if (other is not null)
            {
                return other.Id == task.Id ? false : throw new TaskIssueTakenException(issue.Number, other.Id);
            }

            task.IssueNodeId = issue.NodeId;
            task.IssueNumber = issue.Number;
            task.IssueUrl = issue.Url;
            return true;
        }, cancellationToken);
    }
}
