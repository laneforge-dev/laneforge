using System.Globalization;
using Laneforge.App.Abstraction.Attachments;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Mediator;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Lanes;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Lanes;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Lanes.Deletions.Request;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Tasks.Responses;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Tasks.StartLane;

internal sealed partial class StartTaskLaneHandler(
    ILaneforgeStore store,
    IMediator mediator,
    TaskLaneLinker linker,
    IAttachmentLinks attachments,
    ILogger<StartTaskLaneHandler> logger) : ICommandHandler<StartTaskLaneCommand, StartTaskLaneResponse>
{
    public async ValueTask<StartTaskLaneResponse> Handle(StartTaskLaneCommand command, CancellationToken cancellationToken)
    {
        var taskIds = Distinct(command.TaskIds);
        var tasks = await LoadAsync(taskIds, cancellationToken);
        var primary = tasks[0];
        var laneId = command.LaneId ?? await CreateLaneAsync(primary, command, cancellationToken);
        IReadOnlyList<TaskLaneLinkResult> results;
        try
        {
            results = await linker.LinkAllAsync(taskIds, laneId, cancellationToken);
        }
        catch when (command.LaneId is null)
        {
            await DiscardLaneAsync(primary.RepositoryId, laneId);
            throw;
        }

        var ordered = new List<TaskLaneLinkResult>(results);
        ordered.Sort(static (left, right) => left.Position.CompareTo(right.Position));
        var linked = new List<TaskContract>(ordered.Count);
        var primaryContract = results[0].Task;
        foreach (var result in ordered)
        {
            var contract = result.Created ? await linker.AnnounceAsync(result.Task.Id, laneId, cancellationToken) : result.Task;
            linked.Add(contract);
            if (contract.Id == primary.Id)
            {
                primaryContract = contract;
            }
        }

        if (!command.StartAgent)
        {
            return new StartTaskLaneResponse(primaryContract, laneId, null, null, linked);
        }

        var files = await AttachmentsAsync(InOrder(tasks, ordered), cancellationToken);
        var attachmentIds = new List<Guid>(files.Count + (command.AttachmentIds?.Count ?? 0));
        foreach (var file in files)
        {
            attachmentIds.Add(file.Id);
        }

        foreach (var extra in command.AttachmentIds ?? [])
        {
            if (!attachmentIds.Contains(extra))
            {
                attachmentIds.Add(extra);
            }
        }

        var parts = new List<TaskPromptPart>(linked.Count);
        foreach (var contract in linked)
        {
            parts.Add(new TaskPromptPart(contract.Key, contract.Title, contract.Description));
        }

        var prompt = TaskPrompt.Build(parts, files, command.Instructions);
        try
        {
            var session = await mediator.Send(
                new StartSessionCommand(command.Agent, laneId, prompt, command.PermissionMode, attachmentIds, command.Model, command.Effort),
                cancellationToken);
            return new StartTaskLaneResponse(primaryContract, laneId, session.Id, null, linked);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new StartTaskLaneResponse(primaryContract, laneId, await LatestSessionAsync(laneId, cancellationToken), Problem(exception), linked);
        }
    }

    private static List<Guid> Distinct(IReadOnlyList<Guid> taskIds)
    {
        var result = new List<Guid>(taskIds.Count);
        foreach (var taskId in taskIds)
        {
            if (!result.Contains(taskId))
            {
                result.Add(taskId);
            }
        }

        return result;
    }

    private async Task<List<TaskItemRecord>> LoadAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var tasks = new List<TaskItemRecord>(taskIds.Count);
        foreach (var taskId in taskIds)
        {
            var task = await store.Tasks.GetAsync(taskId, cancellationToken);
            TaskEditor.RequireActive(task);
            if (tasks.Count > 0 && task.RepositoryId != tasks[0].RepositoryId)
            {
                throw new TaskOtherRepositoryException(tasks[0].Id, task.Id);
            }

            tasks.Add(task);
        }

        return tasks;
    }

    private async Task<List<LinkedAttachment>> AttachmentsAsync(IReadOnlyList<TaskItemRecord> tasks, CancellationToken cancellationToken)
    {
        var files = new List<LinkedAttachment>();
        var seen = new HashSet<Guid>();
        foreach (var task in tasks)
        {
            foreach (var file in await attachments.ListForTaskAsync(store, task.Id, cancellationToken))
            {
                if (seen.Add(file.Id))
                {
                    files.Add(file);
                }
            }
        }

        return files;
    }

    private static List<TaskItemRecord> InOrder(IReadOnlyList<TaskItemRecord> tasks, IReadOnlyList<TaskLaneLinkResult> ordered)
    {
        var result = new List<TaskItemRecord>(tasks.Count);
        foreach (var link in ordered)
        {
            foreach (var task in tasks)
            {
                if (task.Id == link.Task.Id)
                {
                    result.Add(task);
                    break;
                }
            }
        }

        return result;
    }

    private async Task<Guid> CreateLaneAsync(TaskItemRecord task, StartTaskLaneCommand command, CancellationToken cancellationToken)
    {
        var key = TaskKey.Compose(task.Prefix, task.Number) ?? string.Create(CultureInfo.InvariantCulture, $"task-{task.Number}");
        var name = string.IsNullOrWhiteSpace(command.LaneName) ? TaskLaneName(task.Title, key) : command.LaneName.Trim();
        var branch = string.IsNullOrWhiteSpace(command.BranchName) ? null : command.BranchName.Trim();
        try
        {
            var lane = await mediator.Send(
                new CreateLaneCommand(task.RepositoryId, name, command.BaseBranch, branch, LaneBranchNames.ForTask(key, name)),
                cancellationToken);
            return lane.Id;
        }
        catch (ValidationException exception)
        {
            throw new ValidationException(AsStartLaneFailures(exception.Failures));
        }
    }

    private static List<ValidationFailure> AsStartLaneFailures(IReadOnlyList<ValidationFailure> failures)
    {
        var result = new List<ValidationFailure>(failures.Count);
        foreach (var failure in failures)
        {
            var property = failure.PropertyName switch
            {
                nameof(CreateLaneCommand.Branch) => nameof(StartTaskLaneCommand.BranchName),
                nameof(CreateLaneCommand.Name) => nameof(StartTaskLaneCommand.LaneName),
                _ => failure.PropertyName
            };
            result.Add(failure with { PropertyName = property });
        }

        return result;
    }

    private static string TaskLaneName(string title, string key)
    {
        var name = LaneNameRules.Shorten(title);
        return LaneNameRules.IsValid(name) ? name : key;
    }

    private async Task DiscardLaneAsync(Guid repositoryId, Guid laneId)
    {
        try
        {
            await mediator.Send(new RequestLaneDeletionCommand(repositoryId, laneId, LaneDeletionMode.Now, RemoveWorktree: true, RemoveAgentFiles: true), CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogDiscardFailed(laneId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Removing lane {LaneId} after its tasks could not be linked failed")]
    private partial void LogDiscardFailed(Guid laneId, Exception exception);

    private static DisplayTextContract Problem(Exception exception) =>
        exception is LaneforgeException known
            ? new DisplayTextContract(known.ErrorCode, known.Message, known.Values)
            : new DisplayTextContract(ErrorCodes.AgentStartFailed, exception.Message, ErrorValues.Empty);

    private async Task<Guid?> LatestSessionAsync(Guid laneId, CancellationToken cancellationToken)
    {
        var sessions = await store.AgentSessions.Where(session => session.LaneId == laneId).ToListAsync(cancellationToken);
        Guid? latest = null;
        var latestAt = DateTimeOffset.MinValue;
        foreach (var session in sessions)
        {
            if (session.CreatedAt >= latestAt)
            {
                latest = session.Id;
                latestAt = session.CreatedAt;
            }
        }

        return latest;
    }
}
