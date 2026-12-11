using System.Text.Json;
using Laneforge.Core.Agents.Json;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Costs.Services;

[ScopedService]
internal sealed class CostEventReader(ILaneforgeDatabase database, AgentEventPricer pricer)
{
    public static readonly string UsageKind = AgentEventKindText.ToText(AgentEventKind.Usage);

    public async Task<(Guid SessionId, AgentEvent Event, DateTimeOffset CreatedAt)[]> ReadAsync(
        IReadOnlyList<string> kinds,
        DateTimeOffset from,
        CancellationToken cancellationToken)
    {
        var visible = (await database.AgentSessions.ListVisibleAsync(cancellationToken)).Select(session => session.Id).ToHashSet();
        var live = (await database.AgentEvents.OfKindsSince(kinds, from).ToListAsync(cancellationToken))
            .Where(record => visible.Contains(record.SessionId))
            .Select(record => (record.SessionId, record.Payload, record.CreatedAt));
        var deleted = kinds.Contains(UsageKind)
            ? await ReadDeletedUsageAsync(from, cancellationToken)
            : [];
        return live
            .Concat(deleted)
            .Select(record => (record.SessionId, Event: Read(record.Payload), record.CreatedAt))
            .Where(entry => entry.Event is not null)
            .Select(entry => (entry.SessionId, pricer.Price(entry.Event!), entry.CreatedAt))
            .ToArray();
    }

    public async Task<IReadOnlyList<AgentSession>> ListDeletedSessionsAsync(CancellationToken cancellationToken)
    {
        var deleted = await database.DeletedSessionCosts
            .Where(session => session.RepositoryId != null)
            .ToListAsync(cancellationToken);
        return
        [
            .. deleted.Select(session => new AgentSession(
                session.Id,
                AgentSessionKind.Observed,
                session.Vendor,
                session.RepositoryId,
                null,
                null,
                session.Cwd,
                null,
                AgentSessionStatus.Stopped,
                session.Title,
                null,
                session.CreatedAt,
                session.DeletedAt))
        ];
    }

    private async Task<(Guid SessionId, string Payload, DateTimeOffset CreatedAt)[]> ReadDeletedUsageAsync(
        DateTimeOffset from,
        CancellationToken cancellationToken)
    {
        var since = from.ToUniversalTime();
        var kept = (await database.DeletedSessionCosts
                .Where(session => session.RepositoryId != null)
                .ToListAsync(cancellationToken))
            .Select(session => session.Id)
            .ToHashSet();
        return
        [
            .. (await database.DeletedUsageEvents.Where(usage => usage.CreatedAt >= since).ToListAsync(cancellationToken))
                .Where(usage => kept.Contains(usage.SessionId))
                .Select(usage => (usage.SessionId, usage.Payload, usage.CreatedAt))
        ];
    }

    private static AgentEvent? Read(string payload)
    {
        try
        {
            return JsonSerializer.Deserialize(payload, AgentEventJsonContext.Default.AgentEvent);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
