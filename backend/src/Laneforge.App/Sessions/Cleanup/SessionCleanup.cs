using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Transcripts;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Messages;
using Laneforge.App.Media.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Cleanup;

[ScopedService]
internal sealed class SessionCleanup(
    IAgentFactory agents,
    ISettings<AgentsSettings> agentSettings,
    LiveSessions liveSessions,
    LiveChannels channels,
    PendingInputCoordinator pendingInputs,
    AttachmentStore attachments)
{
    public async Task StopAsync(AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (liveSessions.Find(session.Id) is { } live)
        {
            await live.InterruptThenStopAsync(LiveStopReason.Deletion, cancellationToken);
        }

        if (session.ExternalSessionId is { } externalId && agents.Get(session.AgentId).Descriptor.LiveMode == AgentLiveMode.Exclusive)
        {
            channels.Disconnect(new LiveChannelKey(session.AgentId, externalId));
        }
    }

    public Task<AgentTranscriptFiles> FindFilesAsync(AgentSessionRecord session, IReadOnlyList<string> knownTranscripts, CancellationToken cancellationToken) =>
        agents.Get(session.AgentId).Transcripts.FindAsync(session.ExternalSessionId, knownTranscripts, agentSettings.Current.For(session.AgentId), cancellationToken);

    public Task DeleteFilesAsync(AgentSessionRecord session, AgentTranscriptFiles files, bool includeLeftovers, CancellationToken cancellationToken) =>
        agents.Get(session.AgentId).Transcripts.DeleteAsync(session.ExternalSessionId, files, includeLeftovers, agentSettings.Current.For(session.AgentId), cancellationToken);

    public async Task MarkDeletedAsync(IUnitOfWork work, AgentSessionRecord session, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await work.Store.AgentEvents.DeleteForSessionAsync(session.Id, cancellationToken);
        foreach (var cursor in await work.Store.ObservedCursors.ForSessionAsync(session.Id, cancellationToken))
        {
            work.Store.ObservedCursors.Remove(cursor);
        }

        await work.Store.LiveMessages.DeleteForSessionAsync(session.Id, cancellationToken);
        await work.Store.SessionMedia.ForSession(session.Id).ExecuteDeleteAsync(cancellationToken);
        await attachments.DeleteSessionAsync(work, session.Id, cancellationToken);
        pendingInputs.ResolveAll(work, session.Id, null, PendingInputStatusContract.Cancelled);
        session.DeletedAt = now;
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionDeleted(session.Id, session.LaneId));
    }

    public void RemoveFolders(Guid sessionId) => attachments.RemoveSessionFolder(sessionId);
}
