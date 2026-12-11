using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Exceptions;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Laneforge.Host.Features.LiveSessions.Models;
using Laneforge.Host.Features.LiveSessions.Options;

namespace Laneforge.Host.Features.LiveSessions.Services;

[ScopedService]
internal sealed class LiveSessionMessenger(
    LiveSessionRegistry registry,
    LiveMessageStore store,
    ILaneforgeDatabase database,
    AgentSessionWriter writer,
    AttachmentStore attachments,
    ObservedSessionIngestor ingestor,
    SessionDiscovery discovery,
    IOptions<LiveSessionOptions> options,
    TimeProvider timeProvider)
{
    public async Task<AgentSessionContract> EnqueueAsync(
        AgentSession session,
        string text,
        IReadOnlyList<StagedAttachment> staged,
        CancellationToken cancellationToken)
    {
        if (session is not { Kind: AgentSessionKind.Observed, ExternalSessionId: { } externalSessionId }
            || !registry.IsConnected(session.Vendor, externalSessionId))
        {
            throw new AgentNotManagedException(session.Id);
        }

        var committed = await attachments.CommitAsync(session.Id, staged, cancellationToken);
        var message = new QueuedLiveMessage(Guid.NewGuid(), session.Id, text, timeProvider.GetUtcNow(), committed);
        try
        {
            await store.AddAsync(message, cancellationToken);
        }
        catch
        {
            await attachments.DeleteAsync(session.Id, committed.Select(attachment => attachment.Id), CancellationToken.None);
            throw;
        }

        if (!registry.TryEnqueue(session.Vendor, externalSessionId, message))
        {
            await store.RemoveAsync(message.Id, CancellationToken.None);
            await attachments.DeleteAsync(session.Id, committed.Select(attachment => attachment.Id), CancellationToken.None);
            throw new AgentNotManagedException(session.Id);
        }

        var stored = await writer.TryTouchAsync(session.Id)
                     ?? await database.AgentSessions.FindAsync(session.Id, cancellationToken)
                     ?? session;
        return stored.ToContract(false, registry);
    }

    public async Task<AgentSessionContract> CancelAsync(Guid sessionId, Guid messageId, CancellationToken cancellationToken)
    {
        var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        if (session.ExternalSessionId is not { } externalSessionId
            || registry.Cancel(session.Vendor, externalSessionId, messageId) is not { } cancelled)
        {
            throw new QueuedMessageNotFoundException(messageId);
        }

        try
        {
            await store.RemoveAsync(cancelled.Id, CancellationToken.None);
        }
        catch
        {
            registry.Restore(session.Vendor, externalSessionId, [cancelled]);
            throw;
        }

        await attachments.DeleteAsync(session.Id, cancelled.Attachments.Select(attachment => attachment.Id), cancellationToken);

        var stored = await writer.TryTouchAsync(session.Id)
                     ?? await database.AgentSessions.FindAsync(session.Id, cancellationToken)
                     ?? session;
        return stored.ToContract(false, registry);
    }

    public async Task ConnectAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        if (!await IsImportedAsync(vendor, externalSessionId, cancellationToken))
        {
            return;
        }

        var wasConnected = registry.IsConnected(vendor, externalSessionId);
        registry.Connect(vendor, externalSessionId);
        if (!wasConnected)
        {
            await PublishAsync(vendor, externalSessionId);
        }
    }

    public async Task DisconnectAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        var dropped = registry.Disconnect(vendor, externalSessionId);
        await store.MarkAsync(dropped, LiveMessageState.Dropped, CancellationToken.None);
        await PublishAsync(vendor, externalSessionId);
    }

    public async Task<string?> TakeAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        if (!await IsImportedAsync(vendor, externalSessionId, cancellationToken))
        {
            return null;
        }

        var wasConnected = registry.IsConnected(vendor, externalSessionId);
        var messages = registry.TakeAll(vendor, externalSessionId);
        if (messages.Count == 0 && !wasConnected)
        {
            await PublishAsync(vendor, externalSessionId);
        }

        return await DeliverAsync(vendor, externalSessionId, messages, cancellationToken);
    }

    public async Task<string?> WaitAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        if (!await IsImportedAsync(vendor, externalSessionId, cancellationToken))
        {
            throw new HookSessionNotImportedException(externalSessionId);
        }

        var wasConnected = registry.IsConnected(vendor, externalSessionId);
        var waiting = registry.WaitAsync(vendor, externalSessionId, options.Value.WaitTimeout, cancellationToken);
        if (!wasConnected)
        {
            await PublishAsync(vendor, externalSessionId);
        }

        var result = await waiting;
        if (result.Superseded)
        {
            throw new HookWaitSupersededException(externalSessionId);
        }

        return await DeliverAsync(vendor, externalSessionId, result.Messages, cancellationToken);
    }

    private async Task<bool> IsImportedAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(externalSessionId))
        {
            return false;
        }

        var session = await database.AgentSessions.FindByExternalIdAsync(vendor, externalSessionId, cancellationToken);
        if (session is null && discovery.Enabled)
        {
            await ingestor.ScanAsync(cancellationToken);
            session = await database.AgentSessions.FindByExternalIdAsync(vendor, externalSessionId, cancellationToken);
        }

        return session is { RepositoryId: not null };
    }

    private async Task<string?> DeliverAsync(
        AgentVendor vendor,
        string externalSessionId,
        IReadOnlyList<QueuedLiveMessage> messages,
        CancellationToken cancellationToken)
    {
        if (messages.Count == 0)
        {
            return null;
        }

        try
        {
            await store.MarkAsync(messages, LiveMessageState.Delivered, cancellationToken);
        }
        catch
        {
            registry.Restore(vendor, externalSessionId, await store.StillQueuedAsync(messages));
            throw;
        }

        await PublishAsync(vendor, externalSessionId);
        return LiveMessageMarker.Format([.. messages.Select(message => AttachmentPromptText.Compose(message.Text, message.Attachments))]);
    }

    private Task PublishAsync(AgentVendor vendor, string externalSessionId) =>
        writer.TryTouchByExternalIdAsync(vendor, externalSessionId);
}
