using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public interface ICoalescingClientEvent : IClientEvent
{
    [JsonIgnore]
    string CoalescingKey { get; }
}
