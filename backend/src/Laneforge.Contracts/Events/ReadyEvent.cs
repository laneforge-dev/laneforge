using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record ReadyEvent(DateTimeOffset ServerTime, bool Resumed) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.Ready;
}
