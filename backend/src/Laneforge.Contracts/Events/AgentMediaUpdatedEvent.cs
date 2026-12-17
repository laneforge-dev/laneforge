using System.Text.Json.Serialization;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.Contracts.Events;

public sealed record AgentMediaUpdatedEvent(Guid SessionId, Guid LaneId, AgentMediaContract Media) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentMediaUpdated;
}
