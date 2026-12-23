using System.Text.Json.Serialization;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.Contracts.Events;

public sealed record UsageLimitsUpdatedEvent(UsageLimitsSnapshotContract Snapshot) : ICoalescingClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.UsageLimitsUpdated;

    [JsonIgnore]
    public string CoalescingKey => Snapshot.AgentId;
}
