using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentEvents;

internal sealed class GetAgentEventsQueryHandler(ILaneforgeDatabase database)
    : IQueryHandler<GetAgentEventsQuery, IReadOnlyList<AgentEventContract>>
{
    public async ValueTask<IReadOnlyList<AgentEventContract>> Handle(GetAgentEventsQuery query, CancellationToken cancellationToken)
    {
        await database.AgentSessions.GetRequiredAsync(query.AgentId, cancellationToken);
        var timeline = database.AgentEvents.Where(
            record => record.Kind != AgentEventKindText.ToText(AgentEventKind.UsageLimits));

        IReadOnlyList<AgentEventRecord> records = query.Before is { } before
            ? [.. (await timeline.LatestForSession(query.AgentId, before, query.Limit).ToListAsync(cancellationToken))
                .OrderBy(record => record.Sequence)]
            : await timeline.ForSession(query.AgentId, query.After ?? 0, query.Limit).ToListAsync(cancellationToken);

        return [.. records.Select(record => record.ToContract())];
    }
}
