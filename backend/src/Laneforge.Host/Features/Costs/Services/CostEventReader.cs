using System.Text.Json;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Host.Features.Costs.Services;

[SingletonService]
internal sealed class CostEventReader(ILaneforgeDatabase database, AgentEventPricer pricer)
{
    public static readonly string UsageKind = AgentEventKindText.ToText(AgentEventKind.Usage);

    public async Task<(Guid SessionId, AgentEvent Event, DateTimeOffset CreatedAt)[]> ReadAsync(
        IReadOnlyList<string> kinds,
        DateTimeOffset from,
        CancellationToken cancellationToken) =>
        (await database.AgentEvents.OfKindsSince(kinds, from).ToListAsync(cancellationToken))
            .Select(record => (record.SessionId, Event: Read(record.Payload), record.CreatedAt))
            .Where(entry => entry.Event is not null)
            .Select(entry => (entry.SessionId, pricer.Price(entry.Event!), entry.CreatedAt))
            .ToArray();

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
