using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public interface IClientEvent
{
    [JsonIgnore]
    string Type { get; }
}
