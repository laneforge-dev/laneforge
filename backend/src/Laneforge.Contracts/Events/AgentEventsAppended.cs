using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record AgentEventsAppended(Guid SessionId, Guid LaneId, long FromSequence, long ToSequence) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentEventsAppended;
}
