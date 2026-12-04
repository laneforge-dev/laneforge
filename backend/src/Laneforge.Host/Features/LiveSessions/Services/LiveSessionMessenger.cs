using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.LiveSessions.Exceptions;
using Laneforge.Core.Agents.Observed;
using Laneforge.Host.Features.LiveSessions.Models;
using Laneforge.Host.Features.LiveSessions.Options;

namespace Laneforge.Host.Features.LiveSessions.Services;

[SingletonService]
internal sealed class LiveSessionMessenger(
    LiveSessionRegistry registry,
    ILaneforgeDatabase database,
    AgentEventPublisher publisher,
    IOptions<LiveSessionOptions> options,
    TimeProvider timeProvider)
{
    public AgentSessionContract Enqueue(AgentSession session, string text)
    {
        if (session is not { Kind: AgentSessionKind.Observed, ExternalSessionId: { } externalSessionId }
            || !registry.TryEnqueue(session.Vendor, externalSessionId, new QueuedLiveMessage(Guid.NewGuid(), text, timeProvider.GetUtcNow())))
        {
            throw new AgentNotManagedException(session.Id);
        }

        publisher.PublishSession(session, false);
        return session.ToContract(false, registry);
    }

    public async Task<AgentSessionContract> CancelAsync(Guid sessionId, Guid messageId, CancellationToken cancellationToken)
    {
        var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        if (session.ExternalSessionId is not { } externalSessionId || !registry.Cancel(session.Vendor, externalSessionId, messageId))
        {
            throw new QueuedMessageNotFoundException(messageId);
        }

        publisher.PublishSession(session, false);
        return session.ToContract(false, registry);
    }

    public async Task ConnectAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        var wasConnected = registry.IsConnected(vendor, externalSessionId);
        registry.Connect(vendor, externalSessionId);
        if (!wasConnected)
        {
            await PublishAsync(vendor, externalSessionId, cancellationToken);
        }
    }

    public async Task DisconnectAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        registry.Disconnect(vendor, externalSessionId);
        await PublishAsync(vendor, externalSessionId, cancellationToken);
    }

    public async Task<string?> TakeAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        var wasConnected = registry.IsConnected(vendor, externalSessionId);
        var messages = registry.TakeAll(vendor, externalSessionId);
        if (messages.Count == 0 && !wasConnected)
        {
            await PublishAsync(vendor, externalSessionId, cancellationToken);
        }

        return await DeliverAsync(vendor, externalSessionId, messages, cancellationToken);
    }

    public async Task<string?> WaitAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        var wasConnected = registry.IsConnected(vendor, externalSessionId);
        var waiting = registry.WaitAsync(vendor, externalSessionId, options.Value.WaitTimeout, cancellationToken);
        if (!wasConnected)
        {
            await PublishAsync(vendor, externalSessionId, cancellationToken);
        }

        var result = await waiting;
        if (result.Superseded)
        {
            throw new HookWaitSupersededException(externalSessionId);
        }

        return await DeliverAsync(vendor, externalSessionId, result.Messages, cancellationToken);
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

        await PublishAsync(vendor, externalSessionId, cancellationToken);
        return LiveMessageMarker.Format([.. messages.Select(message => message.Text)]);
    }

    private async Task PublishAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken)
    {
        if (await FindAsync(vendor, externalSessionId, cancellationToken) is { } session)
        {
            publisher.PublishSession(session, false);
        }
    }

    private Task<AgentSession?> FindAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken) =>
        database.AgentSessions.FindByExternalIdAsync(vendor, externalSessionId, cancellationToken);
}
