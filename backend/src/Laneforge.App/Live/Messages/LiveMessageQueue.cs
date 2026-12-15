using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Live.Exceptions;
using Laneforge.App.Live.Models;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Live.Messages;

[ScopedService]
internal sealed class LiveMessageQueue(AttachmentStore attachments, TimeProvider time)
{
    public async Task<QueuedMessage> EnqueueAsync(IUnitOfWork work, AgentSessionRecord session, string text, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        var committed = await attachments.CommitAsync(work, session.Id, attachmentIds, cancellationToken);
        var ids = new Guid[committed.Count];
        for (var index = 0; index < committed.Count; index++)
        {
            ids[index] = committed[index].Id;
        }

        var now = time.GetUtcNow();
        var record = new LiveMessageRecord
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            Text = text,
            AttachmentIds = LiveMessageAttachmentIds.Write(ids),
            State = LiveMessageState.Queued,
            CreatedAt = now,
            UpdatedAt = now
        };
        work.Store.LiveMessages.Add(record);
        work.Events.Publish(new QueuedMessageChanged(session.Id, session.LaneId, QueuedMessageMapper.ToContract(record, committed)));
        return new QueuedMessage(record.Id, text, committed, now);
    }

    public async Task<QueuedMessage> CancelAsync(IUnitOfWork work, AgentSessionRecord session, Guid messageId, CancellationToken cancellationToken)
    {
        var record = await work.Store.LiveMessages.FirstOrDefaultAsync(
                         message => message.Id == messageId && message.SessionId == session.Id && message.State == LiveMessageState.Queued,
                         cancellationToken)
                     ?? throw new QueuedMessageNotFoundException(session.Id, messageId);
        var resolved = await attachments.FindCommittedAsync(work.Store, session.Id, LiveMessageAttachmentIds.Read(record.AttachmentIds), cancellationToken);
        work.Store.LiveMessages.Remove(record);
        record.State = LiveMessageState.Dropped;
        record.UpdatedAt = time.GetUtcNow();
        work.Events.Publish(new QueuedMessageChanged(session.Id, session.LaneId, QueuedMessageMapper.ToContract(record, resolved)));
        return new QueuedMessage(record.Id, record.Text, resolved, record.CreatedAt);
    }

    public async Task<IReadOnlyList<QueuedMessage>> TakeAllAsync(IUnitOfWork work, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        var queued = await work.Store.LiveMessages.QueuedAsync(session.Id, cancellationToken);
        if (queued.Count == 0)
        {
            return [];
        }

        var allIds = new List<Guid>();
        foreach (var record in queued)
        {
            allIds.AddRange(LiveMessageAttachmentIds.Read(record.AttachmentIds));
        }

        var committed = allIds.Count == 0 ? [] : await attachments.FindCommittedAsync(work.Store, session.Id, allIds, cancellationToken);
        var now = time.GetUtcNow();
        var result = new List<QueuedMessage>(queued.Count);
        foreach (var record in queued)
        {
            var mine = Select(committed, LiveMessageAttachmentIds.Read(record.AttachmentIds));
            record.State = LiveMessageState.Delivered;
            record.UpdatedAt = now;
            work.Store.LiveMessages.Update(record);
            work.Events.Publish(new QueuedMessageChanged(session.Id, session.LaneId, QueuedMessageMapper.ToContract(record, mine)));
            result.Add(new QueuedMessage(record.Id, record.Text, mine, record.CreatedAt));
        }

        return result;
    }

    public async Task DropAllAsync(IUnitOfWork work, AgentSessionRecord session, CancellationToken cancellationToken)
    {
        var queued = await work.Store.LiveMessages.QueuedAsync(session.Id, cancellationToken);
        var now = time.GetUtcNow();
        foreach (var record in queued)
        {
            record.State = LiveMessageState.Dropped;
            record.UpdatedAt = now;
            work.Store.LiveMessages.Update(record);
            work.Events.Publish(new QueuedMessageChanged(session.Id, session.LaneId, QueuedMessageMapper.ToContract(record, [])));
        }
    }

    private static IReadOnlyList<AgentAttachment> Select(IReadOnlyList<AgentAttachment> committed, IReadOnlyList<Guid> ids)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var result = new List<AgentAttachment>(ids.Count);
        foreach (var id in ids)
        {
            foreach (var attachment in committed)
            {
                if (attachment.Id == id)
                {
                    result.Add(attachment);
                    break;
                }
            }
        }

        return result;
    }
}
