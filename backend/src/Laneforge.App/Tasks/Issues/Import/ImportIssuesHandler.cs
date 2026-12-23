using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Git.Models.GitHub;
using Mediator;

namespace Laneforge.App.Tasks.Issues.Import;

internal sealed class ImportIssuesHandler(TaskIssueSource issues, TaskCreator creator, ILaneforgeStore store, TaskViews views, TaskEditor editor, TaskRanking ranking)
    : ICommandHandler<ImportIssuesCommand, IReadOnlyList<TaskContract>>
{
    public async ValueTask<IReadOnlyList<TaskContract>> Handle(ImportIssuesCommand command, CancellationToken cancellationToken)
    {
        var repository = await issues.RepositoryAsync(command.RepositoryId, cancellationToken);
        var open = await issues.ListOpenAsync(repository, cancellationToken);
        var selected = new List<GitHubIssue>(command.Numbers!.Count);
        foreach (var number in Distinct(command.Numbers))
        {
            selected.Add(Find(open, number) ?? await issues.GetAsync(repository, number, cancellationToken));
        }

        var imported = await issues.ImportedAsync(repository.Id, cancellationToken);
        var result = new List<TaskContract>(selected.Count);
        foreach (var issue in selected)
        {
            if (imported.TryGetValue(issue.NodeId, out var existing))
            {
                result.Add(existing is { ArchivedAt: null, DeletedAt: null }
                    ? await views.ToContractAsync(await store.Tasks.GetAsync(existing.Id, cancellationToken), cancellationToken)
                    : await ReviveAsync(existing.Id, cancellationToken));
                continue;
            }

            var task = await creator.CreateAsync(
                new TaskDraft(
                    repository.Id,
                    TaskIssueContent.Title(issue),
                    TaskIssueContent.Description(issue),
                    TaskItemStatus.Backlog,
                    TaskPriority.None,
                    TaskIssueContent.Labels(issue),
                    null,
                    TaskIssueContent.Link(issue)),
                cancellationToken);
            result.Add(task);
        }

        return result;
    }

    private Task<TaskContract> ReviveAsync(Guid taskId, CancellationToken cancellationToken) =>
        editor.EditAsync(taskId, null, null, async (_, task, now, token) =>
        {
            task.ArchivedAt = null;
            task.DeletedAt = null;
            if (task.Status is TaskItemStatus.Done or TaskItemStatus.Cancelled)
            {
                task.Status = TaskItemStatus.Backlog;
                task.Rank = await ranking.TopAsync(TaskItemStatus.Backlog, task.Id, token);
            }

            task.StatusChangedAt = now;
            return true;
        }, cancellationToken);

    private static GitHubIssue? Find(IReadOnlyList<GitHubIssue> issues, int number)
    {
        foreach (var issue in issues)
        {
            if (issue.Number == number)
            {
                return issue;
            }
        }

        return null;
    }

    private static List<int> Distinct(IReadOnlyList<int> numbers)
    {
        var result = new List<int>(numbers.Count);
        foreach (var number in numbers)
        {
            if (!result.Contains(number))
            {
                result.Add(number);
            }
        }

        return result;
    }
}
