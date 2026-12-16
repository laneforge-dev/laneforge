using System.Text.Json.Serialization;
using Laneforge.Contracts.AgentCatalog.Models;

namespace Laneforge.Contracts.Events;

public sealed record AgentAvailabilityChangedEvent(AgentCatalogEntryContract Agent) : ICoalescingClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentAvailabilityChanged;

    [JsonIgnore]
    public string CoalescingKey => Agent.AgentId;
}
