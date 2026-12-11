using Laneforge.Contracts.Features.LaneDeletions.Models;
using Laneforge.Core.Agents.Transcripts.Models;
using Laneforge.Core.Attachments;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.LaneDeletions.Services;

[ScopedService]
internal sealed class ChatDeleter(
    ILaneforgeDatabase database,
    IEnumerable<IAgentTranscriptStore> stores,
    ObservedSessionFiles files,
    AgentSessionManager manager,
    AgentSessionWriter writer,
    AttachmentStore attachments,
    IEventCollection events,
    TimeProvider timeProvider)
{
    public async Task<AgentTranscriptFiles> FindAsync(AgentSession session, CancellationToken cancellationToken)
    {
        var cursors = await database.ObservedLogCursors
            .Where(cursor => cursor.SessionId == session.Id)
            .ToListAsync(cancellationToken);
        return StoreFor(session.Vendor).Find(session.ExternalSessionId, [.. cursors.Select(cursor => cursor.Path)]);
    }

    public async Task<LaneDeletionRunContract> PreviewAsync(AgentSession session, bool running, CancellationToken cancellationToken)
    {
        var found = await FindAsync(session, cancellationToken);
        var folder = attachments.SessionDirectory(session.Id);
        var attachmentCount = Directory.Exists(folder) ? Directory.EnumerateFileSystemEntries(folder).Count() : 0;
        return new LaneDeletionRunContract(
            session.Id,
            session.Vendor.ToContract(),
            session.Title,
            running,
            found.Transcripts,
            found.Leftovers,
            attachmentCount);
    }

    public async Task DeleteAsync(AgentSession session, bool removeAgentFiles, CancellationToken cancellationToken)
    {
        if (session.Kind == AgentSessionKind.Managed)
        {
            await manager.StopForDeletionAsync(session.Id, cancellationToken);
        }

        await files.ScanLock.WaitAsync(cancellationToken);
        try
        {
            var found = await FindAsync(session, cancellationToken);
            await StoreFor(session.Vendor).DeleteAsync(session.ExternalSessionId, found, removeAgentFiles, cancellationToken);

            if (session.ExternalSessionId is { } externalSessionId
                && await database.DeletedSessions
                    .FirstOrDefaultAsync(
                        deleted => deleted.Vendor == session.Vendor && deleted.ExternalSessionId == externalSessionId,
                        cancellationToken) is null)
            {
                database.DeletedSessions.Add(new DeletedSession(Guid.NewGuid(), session.Vendor, externalSessionId, timeProvider.GetUtcNow()));
            }

            await KeepSpendAsync(session, cancellationToken);
            events.AddEvent(new AgentSessionDeleted(session.Id));
            await writer.RemoveAsync(session.Id, cancellationToken);
            foreach (var path in files.States
                         .Where(entry => entry.Value.SessionId == session.Id || found.Transcripts.Contains(entry.Key))
                         .Select(entry => entry.Key)
                         .ToArray())
            {
                files.States.Remove(path);
            }
        }
        finally
        {
            files.ScanLock.Release();
        }
    }

    private async Task KeepSpendAsync(AgentSession session, CancellationToken cancellationToken)
    {
        var usage = await database.AgentEvents
            .Where(record => record.SessionId == session.Id && record.Kind == CostEventReader.UsageKind)
            .ToListAsync(cancellationToken);
        if (usage.Count == 0 || session.RepositoryId is null)
        {
            return;
        }

        database.DeletedSessionCosts.Add(new DeletedSessionCost(
            session.Id,
            session.RepositoryId,
            session.Vendor,
            session.Title,
            session.Cwd,
            session.CreatedAt,
            timeProvider.GetUtcNow()));
        foreach (var record in usage)
        {
            database.DeletedUsageEvents.Add(new DeletedUsageEvent(Guid.NewGuid(), session.Id, record.Payload, record.CreatedAt));
        }
    }

    private IAgentTranscriptStore StoreFor(AgentVendor vendor) => stores.First(store => store.Vendor == vendor);
}
