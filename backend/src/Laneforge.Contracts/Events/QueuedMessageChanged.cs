using System.Text.Json.Serialization;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Events;

public sealed record QueuedMessageChanged(Guid SessionId, Guid LaneId, QueuedAgentMessageContract Message) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentMessageUpdated;
}
