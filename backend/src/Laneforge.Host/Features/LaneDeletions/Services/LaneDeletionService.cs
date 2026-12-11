using Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;
using Laneforge.Contracts.Features.LaneDeletions.Models;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LaneDeletions.Exceptions;
using Laneforge.Host.Features.LaneDeletions.Models;
using Laneforge.Host.Features.LaneDeletions.Options;
using Laneforge.Host.Features.PendingInputs.Services;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.LaneDeletions.Services;

[ScopedService]
internal sealed partial class LaneDeletionService(
    ILaneforgeDatabase database,
    LaneRunResolver resolver,
    ChatDeleter deleter,
    LaneRemover remover,
    AgentSessionWriter writer,
    AgentRunRegistry registry,
    PendingInputService pendingInputs,
    LaneDeletionSignals signals,
    IOptions<LaneDeletionOptions> options,
    TimeProvider timeProvider,
    ILogger<LaneDeletionService> logger)
{
    private static readonly string TextKind = AgentEventKindText.ToText(AgentEventKind.Text);
    private static readonly string PromptKind = AgentEventKindText.ToText(AgentEventKind.Prompt);

    public async Task<LaneDeletionPreviewContract> PreviewAsync(Guid repositoryId, string laneId, CancellationToken cancellationToken)
    {
        var target = await resolver.ResolveAsync(repositoryId, laneId, cancellationToken);
        var pending = await FindPendingAsync(target, cancellationToken) is not null;
        List<LaneDeletionRunContract> runs = [];
        foreach (var run in target.Runs)
        {
            runs.Add(await deleter.PreviewAsync(run, !await IsFinishedAsync(run, cancellationToken), cancellationToken));
        }

        return new LaneDeletionPreviewContract(
            target.LaneId,
            target.IsMain,
            target.WorktreePath,
            target.Branch,
            target.CanRemoveWorktree,
            pending,
            runs);
    }

    public async Task<LaneDeletionResultContract> RequestAsync(
        Guid repositoryId,
        string laneId,
        DeleteLaneRequest request,
        CancellationToken cancellationToken)
    {
        await signals.Lock.WaitAsync(cancellationToken);
        try
        {
            var target = await resolver.ResolveAsync(repositoryId, laneId, cancellationToken);
            if (target.IsMain && request.RemoveWorktree)
            {
                throw new LaneDeletionMainWorktreeException();
            }

            var waiting = 0;
            foreach (var run in target.Runs)
            {
                waiting += await IsFinishedAsync(run, cancellationToken) ? 0 : 1;
            }

            if (waiting > 0 && !request.WhenFinished)
            {
                throw new LaneDeletionAgentRunningException(target.LaneId);
            }

            var deletion = await FindPendingAsync(target, cancellationToken);
            var updated = new LaneDeletion(
                deletion?.Id ?? Guid.NewGuid(),
                target.Repository.Id,
                target.LaneId,
                target.WorktreePath,
                target.Branch,
                request.RemoveWorktree && target.CanRemoveWorktree,
                request.RemoveAgentFiles,
                deletion?.RequestedAt ?? timeProvider.GetUtcNow());
            if (deletion is null)
            {
                database.LaneDeletions.Add(updated);
            }
            else
            {
                database.LaneDeletions.Update(updated);
            }

            await database.SaveChangesAsync(cancellationToken);
            foreach (var run in target.Runs.Where(run => run.LaneDeletionId != updated.Id))
            {
                await writer.UpdateAsync(run.Id, fresh => fresh with { LaneDeletionId = updated.Id }, cancellationToken);
            }

            try
            {
                return await ProcessLockedAsync(updated.Id, cancellationToken);
            }
            catch (AgentTranscriptDeleteException) when (waiting == 0)
            {
                await CancelLockedAsync(updated.Id, cancellationToken);
                throw;
            }
        }
        finally
        {
            signals.Lock.Release();
        }
    }

    public async Task CancelAsync(Guid repositoryId, string laneId, CancellationToken cancellationToken)
    {
        await signals.Lock.WaitAsync(cancellationToken);
        try
        {
            var target = await resolver.ResolveAsync(repositoryId, laneId, cancellationToken);
            var deletion = await FindPendingAsync(target, cancellationToken)
                           ?? throw new LaneDeletionNotPendingException(target.LaneId);
            await CancelLockedAsync(deletion.Id, cancellationToken);
        }
        finally
        {
            signals.Lock.Release();
        }
    }

    public async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        await signals.Lock.WaitAsync(cancellationToken);
        try
        {
            foreach (var deletion in await database.LaneDeletions.ToListAsync(cancellationToken))
            {
                try
                {
                    await ProcessLockedAsync(deletion.Id, cancellationToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogDeletionFailed(deletion.LaneId, exception);
                }
            }
        }
        finally
        {
            signals.Lock.Release();
        }
    }

    private async Task<LaneDeletionResultContract> ProcessLockedAsync(Guid deletionId, CancellationToken cancellationToken)
    {
        if (await database.LaneDeletions.FirstOrDefaultAsync(candidate => candidate.Id == deletionId, cancellationToken) is not { } deletion)
        {
            return new LaneDeletionResultContract(0, 0, false);
        }

        var runs = await database.AgentSessions
            .Where(session => session.LaneDeletionId == deletionId)
            .ToListAsync(cancellationToken);
        var deleted = 0;
        var waiting = 0;
        foreach (var run in runs.OrderBy(run => run.CreatedAt))
        {
            if (!await IsFinishedAsync(run, cancellationToken))
            {
                waiting++;
                continue;
            }

            await deleter.DeleteAsync(run, deletion.RemoveAgentFiles, cancellationToken);
            deleted++;
        }

        if (waiting > 0)
        {
            return new LaneDeletionResultContract(deleted, waiting, false);
        }

        var repository = await database.Repositories.FindAsync(deletion.RepositoryId, cancellationToken);
        if (repository is not null && deletion.RemoveWorktree)
        {
            await remover.RemoveFromDiskAsync(repository, deletion.WorktreePath, deletion.Branch, cancellationToken);
        }

        database.LaneDeletions.Remove(deletion);
        await database.SaveChangesAsync(cancellationToken);
        if (repository is not null)
        {
            await remover.RefreshAsync(repository, cancellationToken);
        }

        return new LaneDeletionResultContract(deleted, 0, repository is not null && deletion.RemoveWorktree);
    }

    private async Task CancelLockedAsync(Guid deletionId, CancellationToken cancellationToken)
    {
        foreach (var run in await database.AgentSessions.Where(session => session.LaneDeletionId == deletionId).ToListAsync(cancellationToken))
        {
            await writer.UpdateAsync(run.Id, fresh => fresh with { LaneDeletionId = null }, cancellationToken);
        }

        if (await database.LaneDeletions.FirstOrDefaultAsync(candidate => candidate.Id == deletionId, cancellationToken) is { } deletion)
        {
            database.LaneDeletions.Remove(deletion);
            await database.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<LaneDeletion?> FindPendingAsync(LaneDeletionTarget target, CancellationToken cancellationToken)
    {
        var repositoryId = target.Repository.Id;
        var laneId = target.LaneId;
        return await database.LaneDeletions.FirstOrDefaultAsync(
            deletion => deletion.RepositoryId == repositoryId && deletion.LaneId == laneId,
            cancellationToken);
    }

    private async Task<bool> IsFinishedAsync(AgentSession run, CancellationToken cancellationToken)
    {
        if (run.Kind == AgentSessionKind.Managed)
        {
            return !registry.IsLive(run.Id)
                   || run.Status is not (AgentSessionStatus.Starting or AgentSessionStatus.Running)
                   || pendingInputs.OpenFor(run.Id).Count > 0;
        }

        if (!await HasCompletedTurnAsync(run, cancellationToken))
        {
            return false;
        }

        var quietSince = timeProvider.GetUtcNow().UtcDateTime - options.Value.QuietWindow;
        return (await deleter.FindAsync(run, cancellationToken)).Transcripts
            .Where(File.Exists)
            .All(path => File.GetLastWriteTimeUtc(path) <= quietSince);
    }

    private async Task<bool> HasCompletedTurnAsync(AgentSession run, CancellationToken cancellationToken)
    {
        var prompt = await database.AgentEvents.LatestOfKind(run.Id, PromptKind).FirstOrDefaultAsync(cancellationToken);
        var completedSequence = (await database.AgentSessions.FindAsync(run.Id, cancellationToken))?.LastResponseSequence;
        return completedSequence is not null
               && (prompt is null || completedSequence > prompt.Sequence);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Deleting lane {LaneId} failed; it is retried later")]
    private partial void LogDeletionFailed(string laneId, Exception exception);
}
