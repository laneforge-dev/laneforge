using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record ResyncEvent : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.Resync;
}
