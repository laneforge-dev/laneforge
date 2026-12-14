using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Messages;
using Laneforge.App.Live.Models;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Runtime;

[ScopedService]
internal sealed class SessionViews(ILaneforgeStore store, LiveSessions liveSessions, LiveChannels channels, Laneforge.App.Attachments.AttachmentPaths paths)
{
    public async Task<AgentSessionContract> ToContractAsync(AgentSessionRecord session, CancellationToken cancellationToken)
    {
        var connected = IsConnected(session);
        if (!connected)
        {
            return SessionMapper.ToContract(session, new SessionRuntimeView(liveSessions.IsLive(session.Id), false, []));
        }

        var queued = await store.LiveMessages.QueuedAsync(session.Id, cancellationToken);
        return SessionMapper.ToContract(session, new SessionRuntimeView(liveSessions.IsLive(session.Id), true, await QueuedAsync(session.Id, queued, cancellationToken)));
    }

    public async Task<IReadOnlyList<AgentSessionContract>> ToContractsAsync(IReadOnlyList<AgentSessionRecord> sessions, CancellationToken cancellationToken)
    {
        var observed = new HashSet<Guid>();
        foreach (var session in sessions)
        {
            if (session.Kind == AgentSessionKindContract.Observed)
            {
                observed.Add(session.Id);
            }
        }

        var queued = await store.LiveMessages.QueuedForAsync(observed, cancellationToken);
        var result = new List<AgentSessionContract>(sessions.Count);
        foreach (var session in sessions)
        {
            var mine = new List<LiveMessageRecord>();
            foreach (var message in queued)
            {
                if (message.SessionId == session.Id)
                {
                    mine.Add(message);
                }
            }

            var messages = mine.Count == 0 ? [] : await QueuedAsync(session.Id, mine, cancellationToken);
            result.Add(SessionMapper.ToContract(session, new SessionRuntimeView(liveSessions.IsLive(session.Id), IsConnected(session), messages)));
        }

        return result;
    }

    public async Task<QueuedAgentMessageContract> ToContractAsync(LiveMessageRecord message, CancellationToken cancellationToken)
    {
        var attachments = await store.Attachments.Where(attachment => attachment.SessionId == message.SessionId).ToListAsync(cancellationToken);
        return QueuedMessageMapper.ToContract(message, Resolve(message, attachments));
    }

    private bool IsConnected(AgentSessionRecord session) =>
        session is { Kind: AgentSessionKindContract.Observed, ExternalSessionId: { } externalId }
        && channels.IsConnected(new LiveChannelKey(session.AgentId, externalId));

    private async Task<IReadOnlyList<QueuedAgentMessageContract>> QueuedAsync(Guid sessionId, IReadOnlyList<LiveMessageRecord> queued, CancellationToken cancellationToken)
    {
        if (queued.Count == 0)
        {
            return [];
        }

        var attachments = await store.Attachments.Where(attachment => attachment.SessionId == sessionId).ToListAsync(cancellationToken);
        var result = new List<QueuedAgentMessageContract>(queued.Count);
        foreach (var message in queued)
        {
            result.Add(QueuedMessageMapper.ToContract(message, Resolve(message, attachments)));
        }

        return result;
    }

    private IReadOnlyList<AgentAttachment> Resolve(LiveMessageRecord message, IReadOnlyList<AttachmentRecord> attachments)
    {
        var ids = LiveMessageAttachmentIds.Read(message.AttachmentIds);
        if (ids.Count == 0)
        {
            return [];
        }

        var result = new List<AgentAttachment>(ids.Count);
        foreach (var id in ids)
        {
            foreach (var row in attachments)
            {
                if (row.Id == id)
                {
                    result.Add(new AgentAttachment(row.Id, row.Name, Path.Combine(paths.AttachmentFolder(message.SessionId, row.Id), row.Name), row.MediaType, row.SizeBytes));
                    break;
                }
            }
        }

        return result;
    }
}
