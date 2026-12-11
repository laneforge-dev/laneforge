using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Store.Exceptions;
using Laneforge.Host.Features.LiveSessions.Events;
using Laneforge.Host.Features.LiveSessions.Models;

namespace Laneforge.Host.Features.LiveSessions.Services;

[ScopedService]
internal sealed class LiveMessageStore(
    ILaneforgeDatabase database,
    IEventCollection events,
    LiveSessionRegistry registry,
    AttachmentStore attachments,
    TimeProvider timeProvider)
{
    public async Task AddAsync(QueuedLiveMessage message, CancellationToken cancellationToken)
    {
        database.LiveMessages.Add(new LiveMessage
        {
            Id = message.Id,
            SessionId = message.SessionId,
            Text = message.Text,
            AttachmentIds = string.Join(',', message.Attachments.Select(attachment => attachment.Id.ToString("N"))),
            State = LiveMessageState.Queued,
            CreatedAt = message.CreatedAt,
            UpdatedAt = message.CreatedAt
        });
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid messageId, CancellationToken cancellationToken)
    {
        if (await database.LiveMessages.FindAsync(messageId, cancellationToken) is { } stored)
        {
            database.LiveMessages.Remove(stored);
            await database.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAsync(IReadOnlyList<QueuedLiveMessage> messages, LiveMessageState state, CancellationToken cancellationToken)
    {
        if (messages.Count == 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        foreach (var message in messages)
        {
            if (await database.LiveMessages.FindAsync(message.Id, cancellationToken) is not { } stored)
            {
                continue;
            }

            stored.State = state;
            stored.UpdatedAt = now;
            database.LiveMessages.Update(stored);
            events.AddEvent(new LiveMessageChanged(message, state, now));
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<QueuedLiveMessage>> StillQueuedAsync(IReadOnlyList<QueuedLiveMessage> messages)
    {
        List<QueuedLiveMessage> queued = [];
        try
        {
            foreach (var message in messages)
            {
                if (await database.LiveMessages.FindAsync(message.Id, CancellationToken.None) is { State: LiveMessageState.Queued })
                {
                    queued.Add(message);
                }
            }
        }
        catch (StoreException)
        {
            return [];
        }

        return queued;
    }

    public async Task RestoreQueuedAsync(CancellationToken cancellationToken)
    {
        var queued = await database.LiveMessages
            .Where(stored => stored.State == LiveMessageState.Queued)
            .OrderBy(stored => stored.CreatedAt)
            .ToListAsync(cancellationToken);
        foreach (var group in queued.GroupBy(stored => stored.SessionId))
        {
            if (await database.AgentSessions.FindAsync(group.Key, cancellationToken) is not { ExternalSessionId: { } externalSessionId } session)
            {
                continue;
            }

            List<QueuedLiveMessage> messages = [];
            foreach (var stored in group)
            {
                messages.Add(new QueuedLiveMessage(
                    stored.Id,
                    stored.SessionId,
                    stored.Text,
                    stored.CreatedAt,
                    await ResolveAttachmentsAsync(stored, cancellationToken)));
            }

            registry.Restore(session.Vendor, externalSessionId, messages);
        }
    }

    private async Task<IReadOnlyList<StoredAttachment>> ResolveAttachmentsAsync(LiveMessage stored, CancellationToken cancellationToken)
    {
        List<StoredAttachment> resolved = [];
        foreach (var id in stored.AttachmentIds.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Guid.TryParse(id, out var attachmentId)
                && await attachments.FindAsync(stored.SessionId, attachmentId, cancellationToken) is { } attachment)
            {
                resolved.Add(attachment);
            }
        }

        return resolved;
    }
}
