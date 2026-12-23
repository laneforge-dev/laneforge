using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks;

[ScopedService]
internal sealed class TaskCreator(
    IUnitOfWorkFactory unitOfWork,
    IRuntimeLocks locks,
    TaskRanking ranking,
    TaskLabelAssigner labels,
    TaskViews views,
    IClientEventPublisher events,
    TimeProvider time)
{
    public async Task<TaskContract> CreateAsync(TaskDraft draft, CancellationToken cancellationToken)
    {
        TaskItemRecord task;
        using (await locks.AcquireAsync(new RepositoryWriteLock(draft.RepositoryId), cancellationToken))
        {
            await using var work = unitOfWork.Begin();
            var repository = await work.Store.Repositories.GetAsync(draft.RepositoryId, cancellationToken);
            var prefixes = await work.Store.RepositoryTaskPrefixes.ForRepositoryAsync(repository.Id, cancellationToken);
            var prefix = (draft.Prefix is null ? prefixes.Default() : prefixes.Get(TaskPrefixRules.Normalize(draft.Prefix)))
                ?? throw new TaskPrefixRequiredException(repository.Id);

            var now = time.GetUtcNow();
            task = new TaskItemRecord
            {
                Id = Guid.CreateVersion7(now),
                RepositoryId = repository.Id,
                Prefix = prefix.Prefix,
                Number = prefix.NextNumber,
                Title = draft.Title,
                Description = draft.Description,
                Status = draft.Status,
                Priority = draft.Priority,
                Rank = await ranking.TopAsync(draft.Status, Guid.Empty, cancellationToken),
                Revision = 1,
                CreatedBySessionId = draft.SessionId,
                UpdatedBySessionId = draft.SessionId,
                CreatedAt = now,
                UpdatedAt = now,
                StatusChangedAt = now,
                IssueNodeId = draft.Issue?.NodeId,
                IssueNumber = draft.Issue?.Number,
                IssueUrl = draft.Issue?.Url
            };
            prefix.NextNumber++;
            work.Store.RepositoryTaskPrefixes.Update(prefix);
            work.Store.Tasks.Add(task);
            await labels.AssignAsync(work, task, draft.Labels, replace: false, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        var contract = await views.ToContractAsync(task, cancellationToken);
        events.Publish(new TaskUpdated(contract));
        return contract;
    }
}
