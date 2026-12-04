using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentEvents;

internal sealed class GetAgentEventsQueryHandler(ILaneforgeDatabase database)
    : IQueryHandler<GetAgentEventsQuery, IReadOnlyList<AgentEventContract>>
{
    public async ValueTask<IReadOnlyList<AgentEventContract>> Handle(GetAgentEventsQuery query, CancellationToken cancellationToken)
    {
        await database.AgentSessions.GetRequiredAsync(query.AgentId, cancellationToken);

        IReadOnlyList<AgentEventRecord> records = query.Before is { } before
            ? [.. (await database.AgentEvents.LatestForSession(query.AgentId, before, query.Limit).ToListAsync(cancellationToken))
                .OrderBy(record => record.Sequence)]
            : await database.AgentEvents.ForSession(query.AgentId, query.After ?? 0, query.Limit).ToListAsync(cancellationToken);

        return [.. records.Select(record => record.ToContract())];
    }
}
