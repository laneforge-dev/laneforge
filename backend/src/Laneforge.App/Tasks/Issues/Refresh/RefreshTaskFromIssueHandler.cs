using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.Refresh;

internal sealed class RefreshTaskFromIssueHandler(ILaneforgeStore store, TaskIssueSource issues, TaskEditor editor, TaskLabelAssigner labels)
    : ICommandHandler<RefreshTaskFromIssueCommand, TaskContract>
{
    public async ValueTask<TaskContract> Handle(RefreshTaskFromIssueCommand command, CancellationToken cancellationToken)
    {
        var current = await store.Tasks.GetAsync(command.TaskId, cancellationToken);
        TaskEditor.RequireActive(current);
        var number = current.IssueNumber ?? throw new TaskNoIssueException(current.Id);
        var repository = await issues.RepositoryAsync(current.RepositoryId, cancellationToken);
        var issue = await issues.GetAsync(repository, number, cancellationToken);
        return await editor.EditAsync(command.TaskId, command.Revision, null, async (work, task, _, token) =>
        {
            TaskEditor.RequireActive(task);
            if (task.IssueNumber != number)
            {
                throw new TaskNoIssueException(task.Id);
            }

            task.Title = TaskIssueContent.Title(issue);
            task.Description = TaskIssueContent.Description(issue);
            task.IssueUrl = issue.Url;
            await labels.AssignAsync(work, task, TaskIssueContent.Labels(issue), replace: false, token);
            return true;
        }, cancellationToken);
    }
}
