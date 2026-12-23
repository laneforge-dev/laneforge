using System.Text.Json.Serialization;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Events;

public sealed record AgentEventAdded(Guid SessionId, Guid LaneId, AgentEventContract Event) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentEvent;
}
