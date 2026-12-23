using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record AgentSessionDeleted(Guid SessionId, Guid LaneId) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentDeleted;
}
